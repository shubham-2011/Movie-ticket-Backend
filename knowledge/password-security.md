# Password Security

## Storage

User and admin passwords are stored only as BCrypt hashes. BCrypt automatically:

- Generates a cryptographically random salt for each password.
- Embeds the salt and cost in the resulting hash string.
- Produces a different stored hash each time the same password is hashed.

Plain-text passwords are not stored in the database or returned by API responses.

## Registration

User registration and admin creation:

- Reject passwords shorter than 6 characters.
- Check for duplicate email addresses.
- Hash the password with `BCrypt.Net.BCrypt.HashPassword`.
- Store the resulting BCrypt hash.

## Login

Login verifies the submitted password with `BCrypt.Net.BCrypt.Verify`. A successful BCrypt verification means the supplied password matches the stored salted hash.

The API does not compare plain-text password strings and does not return password hashes.

## Password changes

Password updates require:

- The current password.
- A new password.
- A confirmed matching new password.

The backend verifies the current password before hashing and storing the new password. Profile updates send `oldPassword` and `newPassword` to the user or admin update endpoint.

## API response treatment

Create, read, and update responses return identity fields such as:

- ID
- Name
- Email
- Role

Password hashes are omitted from these successful responses.

## Remaining security recommendations

- Move JWT and database secrets out of `appsettings.Development.json`.
- Enforce authorization on protected endpoints.
- Derive user/admin identity from validated JWT claims.
- Add stronger password complexity rules and account throttling.
- Move browser authentication from localStorage to secure, HttpOnly cookies for production.
