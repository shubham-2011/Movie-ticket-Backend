# Booking Concurrency and Seat-Locking Design

## 1. Goals and invariants

The booking system should preserve these invariants, even during retries, concurrent requests, process crashes, and delayed payment callbacks:

1. A seat can have at most one confirmed booking for a showtime.
2. A user can hold no more than six seats for one showtime at a time.
3. A multi-seat hold succeeds completely or does not create any hold.
4. Only the owner of a hold can renew or release it.
5. A payment callback can confirm only the reservation that still owns the seats.
6. Repeating the same booking request or payment event does not create duplicate effects.
7. The database is the final authority for confirmed bookings and seat ownership. Redis locks are temporary coordination, not proof of payment or booking.

The six-seat limit below is per user and per showtime. A truly global per-user cap across all showtimes requires coordination across Redis Cluster hash slots or a database-enforced reservation counter.

## 2. Suggested relational schema

The existing `Seat` entity represents a physical seat on a screen. Availability belongs to a particular showtime, so keep showtime inventory separate from physical seat definitions.

### Showtime seat inventory

```sql
CREATE TABLE ShowtimeSeats (
    ShowtimeId       INT NOT NULL,
    SeatId           INT NOT NULL,
    Status           VARCHAR(16) NOT NULL DEFAULT 'Available',
    ReservationId    CHAR(36) NULL,
    HoldToken         CHAR(36) NULL,
    HoldExpiresAt     DATETIME(6) NULL,
    BookingId         INT NULL,
    Version           BIGINT NOT NULL DEFAULT 0,
    PRIMARY KEY (ShowtimeId, SeatId),
    INDEX IX_ShowtimeSeats_StatusExpiry (ShowtimeId, Status, HoldExpiresAt),
    INDEX IX_ShowtimeSeats_Reservation (ReservationId),
    CONSTRAINT FK_ShowtimeSeats_Showtimes
        FOREIGN KEY (ShowtimeId) REFERENCES Showtimes(Id),
    CONSTRAINT FK_ShowtimeSeats_Seats
        FOREIGN KEY (SeatId) REFERENCES Seats(Id)
);
```

`Status` is one of `Available`, `Held`, or `Booked`. A held row has a reservation, token, and expiry. A booked row has a booking ID. Use a check constraint where the MySQL version supports it, and enforce the same state rules in application code.

### Reservation

```sql
CREATE TABLE Reservations (
    Id                CHAR(36) NOT NULL PRIMARY KEY,
    ShowtimeId        INT NOT NULL,
    UserId            INT NOT NULL,
    SessionId         VARCHAR(100) NOT NULL,
    IdempotencyKey    VARCHAR(100) NOT NULL,
    HoldToken         CHAR(36) NOT NULL,
    Status            VARCHAR(24) NOT NULL,
    ExpiresAt         DATETIME(6) NOT NULL,
    CreatedAt         DATETIME(6) NOT NULL,
    UpdatedAt         DATETIME(6) NOT NULL,
    UNIQUE KEY UX_Reservations_User_Idempotency (UserId, IdempotencyKey),
    UNIQUE KEY UX_Reservations_HoldToken (HoldToken),
    INDEX IX_Reservations_Showtime_User_Status (ShowtimeId, UserId, Status),
    CONSTRAINT FK_Reservations_Showtimes
        FOREIGN KEY (ShowtimeId) REFERENCES Showtimes(Id),
    CONSTRAINT FK_Reservations_Users
        FOREIGN KEY (UserId) REFERENCES Users(Id)
);
```

Suggested reservation states: `Holding`, `Held`, `PaymentPending`, `Confirmed`, `Expired`, `Failed`, `RefundPending`, and `Refunded`.

### Reservation seats

```sql
CREATE TABLE ReservationSeats (
    ReservationId CHAR(36) NOT NULL,
    ShowtimeId    INT NOT NULL,
    SeatId        INT NOT NULL,
    Price         DECIMAL(10,2) NOT NULL,
    PRIMARY KEY (ReservationId, SeatId),
    UNIQUE KEY UX_ReservationSeats_Showtime_Seat (ShowtimeId, SeatId),
    CONSTRAINT FK_ReservationSeats_Reservations
        FOREIGN KEY (ReservationId) REFERENCES Reservations(Id),
    CONSTRAINT FK_ReservationSeats_ShowtimeSeats
        FOREIGN KEY (ShowtimeId, SeatId)
        REFERENCES ShowtimeSeats(ShowtimeId, SeatId)
);
```

The unique `(ShowtimeId, SeatId)` key prevents two active or confirmed reservations from claiming the same inventory row. When a reservation expires, remove or archive its `ReservationSeats` rows in the same transaction that releases its inventory.

### Payment idempotency and refunds

```sql
CREATE TABLE PaymentEvents (
    Id             BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    Provider       VARCHAR(32) NOT NULL,
    ProviderEventId VARCHAR(150) NOT NULL,
    PaymentId      VARCHAR(150) NULL,
    ReservationId  CHAR(36) NOT NULL,
    EventType      VARCHAR(64) NOT NULL,
    ReceivedAt     DATETIME(6) NOT NULL,
    UNIQUE KEY UX_PaymentEvents_Provider_Event (Provider, ProviderEventId),
    UNIQUE KEY UX_PaymentEvents_Provider_Payment (Provider, PaymentId)
);

CREATE TABLE PaymentOutbox (
    Id             BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    ReservationId  CHAR(36) NOT NULL,
    Action         VARCHAR(32) NOT NULL,
    IdempotencyKey VARCHAR(150) NOT NULL,
    Payload        JSON NOT NULL,
    Status         VARCHAR(16) NOT NULL DEFAULT 'Pending',
    CreatedAt      DATETIME(6) NOT NULL,
    UNIQUE KEY UX_PaymentOutbox_Idempotency (IdempotencyKey)
);
```

Record a refund request in the outbox in the same database transaction that rejects a late payment. A background worker retries the gateway refund using the stable idempotency key.

## 3. Redis key layout

Use the showtime as the Redis Cluster hash tag so every key touched by one showtime's Lua script is in the same slot:

```text
show:{<showtimeId>}:seat:<seatId>                  -> opaque hold token, TTL
show:{<showtimeId>}:user:<userId>:active-seats     -> sorted set: seatId -> expiry epoch ms
```

Use an unpredictable UUID as the hold token. Persist its association with the user, session, and reservation in SQL. Do not treat a client-supplied user ID as authenticated identity; derive it from a validated access token.

## 4. Atomic multi-seat acquire script

Call the script with the seat lock keys followed by the user's active-seat sorted-set key. Sort and deduplicate seat IDs in the application before building `KEYS`; reject empty or oversized requests. All keys must contain the same showtime hash tag.

Arguments:

1. `ARGV[1]`: opaque hold token
2. `ARGV[2]`: TTL in seconds
3. `ARGV[3]`: maximum active seats for this user/showtime
4. `ARGV[4]`: requested seat count
5. `ARGV[5..]`: seat IDs in the same order as the seat keys

```lua
local token = ARGV[1]
local ttl = tonumber(ARGV[2])
local maxSeats = tonumber(ARGV[3])
local count = tonumber(ARGV[4])
local activeKey = KEYS[count + 1]

if not token or not ttl or ttl <= 0 or not maxSeats or not count or count <= 0 then
    return { "INVALID" }
end

local nowParts = redis.call("TIME")
local nowMs = (tonumber(nowParts[1]) * 1000) + math.floor(tonumber(nowParts[2]) / 1000)
local expiryMs = nowMs + (ttl * 1000)

redis.call("ZREMRANGEBYSCORE", activeKey, "-inf", nowMs)

local newSeats = 0
for i = 1, count do
    local seatKey = KEYS[i]
    local current = redis.call("GET", seatKey)

    if current and current ~= token then
        return { "TAKEN", ARGV[4 + i] }
    end

    if not current then
        newSeats = newSeats + 1
    end
end

local activeCount = redis.call("ZCARD", activeKey)
if activeCount + newSeats > maxSeats then
    return { "LIMIT", tostring(activeCount), tostring(maxSeats) }
end

for i = 1, count do
    local seatKey = KEYS[i]
    local seatId = ARGV[4 + i]
    redis.call("SET", seatKey, token, "EX", ttl)
    redis.call("ZADD", activeKey, expiryMs, seatId)
end

return { "OK", tostring(expiryMs) }
```

Lua scripts execute atomically in Redis. The script validates every seat and the user's limit before changing any lock, so it cannot leave a partial Redis batch. A repeated request using the same token is safe to retry; a different token cannot take a seat already held by another request.

The active-seat sorted set is an index for enforcing the cap. Expired members are pruned on each acquisition. A periodic cleanup job may additionally prune inactive user keys.

## 5. Owner-checked release script

Never delete a seat lock based only on the seat key. Compare the stored token before deleting, so late cleanup from an older reservation cannot remove a newer owner's lock.

```lua
local token = ARGV[1]
local count = tonumber(ARGV[2])
local activeKey = KEYS[count + 1]
local released = 0

for i = 1, count do
    local seatKey = KEYS[i]
    local seatId = ARGV[2 + i]
    if redis.call("GET", seatKey) == token then
        redis.call("DEL", seatKey)
        redis.call("ZREM", activeKey, seatId)
        released = released + 1
    end
end

return released
```

## 6. Acquire and commit flow

1. Authenticate the user; derive `UserId` from the validated JWT.
2. Require an `Idempotency-Key`. Look up `(UserId, IdempotencyKey)` in `Reservations`. Return the existing reservation for a replay instead of creating another.
3. Validate that all requested seats belong to the showtime's screen. Sort and deduplicate seat IDs.
4. Create an opaque reservation ID and hold token.
5. Acquire all temporary Redis seat locks with the Lua script. If any seat is taken or the six-seat limit would be exceeded, return a conflict without modifying any locks.
6. In one SQL transaction, lock the corresponding `ShowtimeSeats` rows in ascending `SeatId` order (`SELECT ... FOR UPDATE`). Confirm every row is `Available`, or is `Held` with an expiry at or before database UTC time.
7. Insert the reservation and reservation-seat rows, then set all inventory rows to `Held` with the same reservation, token, and database-calculated expiry. Commit the transaction.
8. If SQL fails, invoke the owner-checked Redis release script. The operation must not report a hold as successful unless the SQL transaction committed.
9. Return the reservation ID, hold expiry, and server-calculated total. Do not accept the price total from the client.

Acquiring locks in sorted order is also the canonical database row-lock order. It reduces deadlocks when requests contain overlapping seat groups.

## 7. Payment callback and expiration races

Payment callbacks are at-least-once. Verify the provider signature before processing, then insert the provider event into `PaymentEvents`. If its unique key already exists, return success without reapplying the event.

For a successful payment:

1. Start a SQL transaction.
2. Lock the reservation and all its inventory rows in ascending seat order.
3. Confirm the reservation is still `Held` or `PaymentPending`, its token still matches all held rows, and its expiry is later than **database UTC time**.
4. If valid, mark the reservation `Confirmed`, the inventory rows `Booked`, and attach the booking/payment IDs. Commit.
5. If invalid or expired, do not book the seats. Record `RefundPending` and a refund outbox message in the same transaction. Commit and let a worker issue the idempotent refund.
6. After a successful confirmation or expiration, release temporary Redis locks using the token-checked release script.

If another buyer took an expired seat, the old payment callback cannot overwrite the new owner's database state because the conditional ownership checks fail. It triggers a refund instead.

For expiry, a worker can locate expired held reservations using an index on `ExpiresAt`, lock affected rows in canonical order, and release only rows still owned by that reservation/token. Use database UTC time (`UTC_TIMESTAMP(6)`), not application server clocks.

## 8. Failure, retries, and operational protection

- **Double click/network retry:** same user and idempotency key returns the original reservation or result.
- **Different tabs/devices:** each attempt has a distinct session/token, but the per-user/showtime cap still applies.
- **Partial multi-seat request:** Lua validates all seats before acquiring any; SQL then commits all inventory rows together.
- **Stale Redis entry:** use an atomic TTL and owner-checked release. Database hold expiry remains authoritative.
- **Redis unavailable:** fail closed for new holds or use a clearly defined SQL-only reservation path; never silently claim a Redis lock was obtained.
- **Payment webhook duplicate:** deduplicate by provider event ID and payment ID.
- **Gateway refund retry:** use a transactional outbox and a stable gateway idempotency key.
- **Bot hoarding:** rate-limit acquisition attempts per account/IP; require authentication; enforce the active-seat cap and short hold TTL.
- **Traffic spikes:** place a waiting room before the booking path and cap concurrent work. Keep SQL transactions short; do not hold row locks while calling a payment provider.
- **Read consistency:** serve seat availability from the primary database or a coherent cache. Do not trust a lagging replica as the authority for a new reservation.
- **General admission:** use a conditional inventory decrement such as `UPDATE ... SET Available = Available - @count WHERE Id = @id AND Available >= @count`; check affected rows and commit with reservation creation.

## 9. Important limitations and rollout

The current application uses a serializable SQL transaction to check whether selected seats are already booked. That helps prevent concurrent duplicate bookings, but it does not yet provide idempotency keys, temporary seat holds, payment-event deduplication, or Redis coordination.

Implement this design incrementally:

1. Add and backfill `ShowtimeSeats` rows for existing showtimes and seats.
2. Add reservation, reservation-seat, payment-event, and outbox tables.
3. Add idempotency handling and SQL conditional ownership checks.
4. Add Redis with TLS/authentication, bounded TTLs, monitoring, and tested Lua scripts.
5. Add payment webhook idempotency and refund outbox processing.
6. Run concurrency tests for overlapping seat groups, duplicate requests, expiry boundaries, Redis failure, and duplicate payment events before enabling production traffic.

Do not expose raw Redis keys, hold tokens, payment secrets, or database credentials to clients or logs.
