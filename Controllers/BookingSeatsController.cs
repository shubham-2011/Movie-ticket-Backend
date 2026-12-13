using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore; // ✅ IMPORTANT

namespace dotnet_movie_api.Controllers
{
    public class SeatHoldRequestDto
    {
        public int ShowtimeId { get; set; }
        public List<int> SeatIds { get; set; } = new();
    }

    public class SeatHoldResponseDto
    {
        public Guid LockToken { get; set; }
        public DateTime ExpiresAt { get; set; }
        public List<int> SeatIds { get; set; } = new();
    }

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<BookingController> _logger;

        public BookingController(AppDbContext context, ILogger<BookingController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost("holds")]
        public async Task<IActionResult> HoldSeats(SeatHoldRequestDto dto)
        {
            if (dto.SeatIds.Count == 0 || dto.SeatIds.Distinct().Count() != dto.SeatIds.Count)
                return BadRequest("Select one or more distinct seats.");

            var ownerKey = GetOwnerKey();
            if (ownerKey == null) return Forbid();

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var showtime = await LockShowtimeAsync(dto.ShowtimeId);
                if (showtime == null) return BadRequest("Invalid ShowtimeId.");

                var now = DateTime.UtcNow;
                await RemoveExpiredHoldsAsync(dto.ShowtimeId, now);

                var alreadyBooked = await _context.BookingSeats
                    .Include(bs => bs.Booking)
                    .Where(bs => bs.Booking.ShowtimeId == dto.ShowtimeId &&
                                 bs.Booking.Status != "Cancelled" &&
                                 dto.SeatIds.Contains(bs.SeatId))
                    .Select(bs => bs.SeatId)
                    .ToListAsync();
                if (alreadyBooked.Count > 0)
                    return Conflict(new { message = "One or more seats are already sold.", seatIds = alreadyBooked });

                var existingHolds = await _context.SeatHolds
                    .Where(hold => hold.ShowtimeId == dto.ShowtimeId)
                    .ToListAsync();
                var ownedHolds = existingHolds
                    .Where(hold => hold.OwnerKey == ownerKey)
                    .ToList();
                if (ownedHolds.Count > 0)
                    _context.SeatHolds.RemoveRange(ownedHolds);

                var heldSeats = existingHolds
                    .Where(hold => hold.OwnerKey != ownerKey &&
                                   dto.SeatIds.Contains(hold.SeatId))
                    .Select(hold => hold.SeatId)
                    .Distinct()
                    .ToList();
                if (heldSeats.Count > 0)
                    return Conflict(new { message = "One or more seats are temporarily held.", seatIds = heldSeats });

                var seats = await _context.Seats
                    .Where(seat => dto.SeatIds.Contains(seat.Id) && seat.ScreenId == showtime.ScreenId)
                    .Select(seat => seat.Id)
                    .ToListAsync();
                if (seats.Count != dto.SeatIds.Count)
                    return BadRequest("Some seats are invalid or don't belong to this screen.");

                var expiresAt = now.AddMinutes(10);
                var lockToken = Guid.NewGuid();
                var holds = dto.SeatIds.Select(seatId => new SeatHold
                {
                    ShowtimeId = dto.ShowtimeId,
                    SeatId = seatId,
                    OwnerKey = ownerKey,
                    LockToken = lockToken,
                    CreatedAt = now,
                    ExpiresAt = expiresAt
                }).ToList();

                await _context.SeatHolds.AddRangeAsync(holds);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new SeatHoldResponseDto
                {
                    LockToken = lockToken,
                    ExpiresAt = expiresAt,
                    SeatIds = dto.SeatIds
                });
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("Duplicate") == true ||
                                               ex.InnerException?.Message.Contains("unique") == true)
            {
                await transaction.RollbackAsync();
                return Conflict(new { message = "A seat became unavailable. Please choose again." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Seat hold failed for showtime {ShowtimeId}", dto.ShowtimeId);
                return StatusCode(500, "Seats could not be held.");
            }
        }

        [HttpPost("holds/{lockToken}/refresh")]
        public async Task<IActionResult> RefreshHold(Guid lockToken)
        {
            var ownerKey = GetOwnerKey();
            if (ownerKey == null) return Forbid();

            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var holds = await _context.SeatHolds
                .Where(hold => hold.LockToken == lockToken && hold.OwnerKey == ownerKey)
                .ToListAsync();
            if (holds.Count == 0)
            {
                await transaction.RollbackAsync();
                return Conflict("Seat hold expired or does not belong to you.");
            }

            var showtimeId = holds[0].ShowtimeId;
            await LockShowtimeAsync(showtimeId);
            var now = DateTime.UtcNow;
            var expiresAt = now.AddMinutes(10);
            foreach (var hold in holds)
            {
                hold.ExpiresAt = expiresAt;
                hold.CreatedAt = now;
            }
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return Ok(new { lockToken, expiresAt });
        }

        [HttpDelete("holds/{lockToken}")]
        public async Task<IActionResult> ReleaseHold(Guid lockToken)
        {
            var ownerKey = GetOwnerKey();
            if (ownerKey == null) return Forbid();

            var holds = await _context.SeatHolds
                .Where(hold => hold.LockToken == lockToken && hold.OwnerKey == ownerKey)
                .ToListAsync();
            if (holds.Count == 0) return NotFound();

            _context.SeatHolds.RemoveRange(holds);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ✅ GET: api/Booking (Get all bookings)
        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<IEnumerable<Booking>>> GetBookings()
        {
            return await _context.Bookings
                .Include(b => b.Showtime).ThenInclude(s => s.Movie)
                .Include(b => b.SelectedSeats).ThenInclude(bs => bs.Seat)
                .Include(b => b.User)
                .ToListAsync();
        }

        // ✅ GET: api/Booking/5 (Get Bill/Booking Details)
        [HttpGet("{id}")]
        public async Task<ActionResult<Booking>> GetBooking(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Admin)
                .Include(b => b.Showtime).ThenInclude(s => s.Movie)
                .Include(b => b.Showtime).ThenInclude(s => s.Screen).ThenInclude(sc => sc.Theater)
                .Include(b => b.SelectedSeats).ThenInclude(bs => bs.Seat)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
                return NotFound();

            if (!CanAccessBooking(booking))
                return Forbid();

            return booking;
        }

        // ✅ POST: api/Booking (Create Booking with ACID Properties)
        [HttpPost]
        public async Task<ActionResult<Booking>> CreateBooking(BookingRequestDto dto)
        {
            if (dto.SeatIds == null || dto.SeatIds.Count == 0 ||
                dto.SeatIds.Distinct().Count() != dto.SeatIds.Count)
                return BadRequest("Select one or more distinct seats.");

            if (!int.TryParse(User.FindFirst("id")?.Value, out var actorId))
                return Forbid();

            var isAdmin = User.IsInRole("admin");
            if ((!isAdmin && dto.AdminId.HasValue) ||
                (isAdmin && dto.UserId.HasValue) ||
                (dto.UserId.HasValue && dto.UserId.Value != actorId) ||
                (dto.AdminId.HasValue && dto.AdminId.Value != actorId))
                return Forbid();

            var userId = isAdmin ? (int?)null : actorId;
            var adminId = isAdmin ? (int?)actorId : null;

            // Start a Transaction (Atomicity & Isolation)
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            
            try
            {
                // 2. Validate User/Admin Existence (Consistency)
                if (userId.HasValue && !await _context.Users.AnyAsync(u => u.Id == userId.Value))
                    return Forbid();
                
                if (adminId.HasValue && !await _context.Admins.AnyAsync(a => a.Id == adminId.Value))
                    return Forbid();

                // 3. Validate Showtime (Consistency)
                var showtime = await LockShowtimeAsync(dto.ShowtimeId);
                if (showtime == null) return BadRequest("Invalid ShowtimeId.");

                var now = DateTime.UtcNow;
                await RemoveExpiredHoldsAsync(dto.ShowtimeId, now);

                var ownerKey = GetOwnerKey();
                if (ownerKey == null) return Forbid();

                if (dto.LockToken.HasValue)
                {
                    var holds = await _context.SeatHolds
                        .Where(hold => hold.LockToken == dto.LockToken.Value &&
                                       hold.OwnerKey == ownerKey &&
                                       hold.ShowtimeId == dto.ShowtimeId &&
                                       hold.ExpiresAt > now)
                        .Select(hold => hold.SeatId)
                        .ToListAsync();

                    if (holds.Count != dto.SeatIds.Count ||
                        holds.Any(seatId => !dto.SeatIds.Contains(seatId)) ||
                        dto.SeatIds.Any(seatId => !holds.Contains(seatId)))
                        return Conflict("Seat hold expired or does not match this booking.");
                }

                // 4. Check if seats are already booked for THIS showtime (Isolation)
                // In Serializable isolation, this check is protected against concurrent modifications
                var alreadyBooked = await _context.BookingSeats
                    .Include(bs => bs.Booking)
                    .AnyAsync(bs => bs.Booking.ShowtimeId == dto.ShowtimeId &&
                                    bs.Booking.Status != "Cancelled" &&
                                    dto.SeatIds.Contains(bs.SeatId));

                if (alreadyBooked)
                    return BadRequest("One or more seats are already booked for this show.");

                // 5. Validate Seats belong to the Screen (Consistency)
                var seats = await _context.Seats
                    .Where(s => dto.SeatIds.Contains(s.Id) && s.ScreenId == showtime.ScreenId)
                    .OrderBy(s => s.Id)
                    .ToListAsync();

                if (seats.Count != dto.SeatIds.Count)
                    return BadRequest("Some seats are invalid or don't belong to this screen.");

                // 6. Create Booking (Atomicity - Part 1)
                var booking = new Booking
                {
                    UserId = userId,
                    AdminId = adminId,
                    ShowtimeId = dto.ShowtimeId,
                    BookingTime = DateTime.UtcNow,
                    TotalAmount = seats.Sum(s => s.Price),
                    Status = "Confirmed"
                };

                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync(); // Save to get Booking.Id

                // 7. Create BookingSeats (Atomicity - Part 2)
                var bookingSeats = dto.SeatIds.Select(seatId => new BookingSeat
                {
                    BookingId = booking.Id,
                    SeatId = seatId
                }).ToList();

                _context.BookingSeats.AddRange(bookingSeats);
                await _context.SaveChangesAsync();

                if (dto.LockToken.HasValue)
                {
                    var heldSeats = await _context.SeatHolds
                        .Where(hold => hold.LockToken == dto.LockToken.Value &&
                                       hold.OwnerKey == ownerKey)
                        .ToListAsync();
                    _context.SeatHolds.RemoveRange(heldSeats);
                    await _context.SaveChangesAsync();
                }

                // Commit Transaction (Durability)
                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetBooking), new { id = booking.Id }, booking);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Booking creation failed for showtime {ShowtimeId}", dto.ShowtimeId);
                return StatusCode(500, "Booking could not be completed.");
            }
        }

        // ✅ GET: api/Booking/user/5 (Get user's bookings)
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Booking>>> GetUserBookings(int userId)
        {
            if (!User.IsInRole("admin") &&
                User.FindFirst("id")?.Value != userId.ToString())
                return Forbid();

            return await _context.Bookings
                .Where(b => b.UserId == userId)
                .Include(b => b.Showtime).ThenInclude(s => s.Movie)
                .Include(b => b.Showtime).ThenInclude(s => s.Screen).ThenInclude(sc => sc.Theater)
                .Include(b => b.SelectedSeats).ThenInclude(bs => bs.Seat)
                .ToListAsync();
        }

        // ✅ GET: api/Booking/admin/{adminId} (Get admin's personal bookings)
        [HttpGet("admin/{adminId}")]
        public async Task<ActionResult<IEnumerable<Booking>>> GetAdminBookings(int adminId)
        {
            if (!User.IsInRole("admin") ||
                User.FindFirst("id")?.Value != adminId.ToString())
                return Forbid();

            return await _context.Bookings
                .Where(b => b.AdminId == adminId)
                .Include(b => b.Showtime).ThenInclude(s => s.Movie)
                .Include(b => b.Showtime).ThenInclude(s => s.Screen).ThenInclude(sc => sc.Theater)
                .Include(b => b.SelectedSeats).ThenInclude(bs => bs.Seat)
                .ToListAsync();
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.SelectedSeats)
                .FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null) return NotFound();
            if (!CanAccessBooking(booking)) return Forbid();
            if (booking.Status == "Cancelled") return Ok(booking);

            booking.Status = "Cancelled";
            await _context.SaveChangesAsync();
            return Ok(booking);
        }

        private string? GetOwnerKey()
        {
            if (!int.TryParse(User.FindFirst("id")?.Value, out var actorId))
                return null;

            return User.IsInRole("admin") ? $"admin:{actorId}" : $"user:{actorId}";
        }

        private async Task<Showtime?> LockShowtimeAsync(int showtimeId)
        {
            return await _context.Showtimes
                .FromSqlInterpolated($"SELECT * FROM Showtimes WHERE Id = {showtimeId} FOR UPDATE")
                .Include(showtime => showtime.Screen)
                .FirstOrDefaultAsync();
        }

        private async Task RemoveExpiredHoldsAsync(int showtimeId, DateTime now)
        {
            var expired = await _context.SeatHolds
                .Where(hold => hold.ShowtimeId == showtimeId && hold.ExpiresAt <= now)
                .ToListAsync();
            if (expired.Count > 0)
                _context.SeatHolds.RemoveRange(expired);
        }

        private bool CanAccessBooking(Booking booking)
        {
            if (User.IsInRole("admin"))
                return true;

            return int.TryParse(User.FindFirst("id")?.Value, out var userId) &&
                   booking.UserId == userId;
        }
    }
}