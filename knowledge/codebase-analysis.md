# Movie Ticket Codebase Analysis

## 1. Executive summary

The workspace contains a full-stack movie ticket booking application:

- **Frontend:** Angular 18 standalone components, TypeScript, HTML, and CSS.
- **Backend:** ASP.NET Core 8 Web API, Entity Framework Core, and Pomelo for MySQL.
- **Database:** MySQL database `movieticket_v2`, with EF migrations.
- **Core flows:** movie discovery, location/theater selection, showtimes, seat selection, booking, reviews, authentication, and admin CRUD.

The frontend compiles in development mode, but its production build currently fails because component CSS and the initial bundle exceed configured budgets. The backend now builds after excluding nested demo/project folders, although Windows Application Control blocked execution of the rebuilt assembly during API verification.

The main architecture and security gaps are:

1. API URLs are hard-coded to `http://localhost:5002`.
2. Development DB/JWT secrets have been moved to local .NET user-secrets; production secret provisioning and rotation remain deployment work.
3. Development CORS is restricted to the local frontend origins.
4. The API requires JWT authentication by default, with explicit public browse/login endpoints, admin-only management routes, and account/booking/review ownership checks.
5. The frontend route guard is role-based and uses mutable browser storage; backend authorization is the actual access-control boundary.
6. The current global CSS is a dark indigo/glass theme that does not implement the oxblood/gold persona.
7. There are duplicate, stale, demo, and generated projects inside the backend source tree.

## 2. Repository inventory

### Frontend

- 75 TypeScript files
- 25 HTML templates
- 25 CSS files
- Angular standalone application using `src/main.ts` and `src/app/app.config.ts`
- Primary routes are defined in `src/app/app.routes.ts`
- API base URL is repeated in services and components instead of centralized configuration

### Backend

- 16 controller files
- 14 domain/module classes
- 19 migration-related source files
- MySQL context in `Databace/AppDbContext.cs`
- Booking transaction logic in `Controllers/BookingSeatsController.cs`
- API project target: .NET 8

The backend also contains unrelated nested projects:

- `Hello/`
- `basic/`
- `basics/`

These directories contain executable/demo sources and generated build output. Their contents are inside the directory tree scanned by the main `dotnet-movie-api.csproj`, causing compilation conflicts.

## 3. Frontend architecture

### Bootstrap and routing

`src/main.ts` bootstraps `AppComponent` directly and provides both router and HTTP client.

Routes:

- `/` - home and movie discovery
- `/theatres` - theater discovery
- `/movie/:id` - movie/show card
- `/shows/:id` - showtime selection
- `/seats/:id` - seat grid
- `/register` - registration
- `/login` - login
- `/dashboard` - admin dashboard, protected by `adminGuard`
- `/profile` - user/admin profile
- `/summary` - booking summary

### Application shell

`AppComponent` imports navbar, footer, movie, seat, show, and admin components, but several imports are unused or only used to make standalone components available. It also toggles shell rendering based on whether the URL contains `/dashboard`.

### Pages and features

- Home combines navbar, movie cards, and recommendations.
- Theater page discovers nearby locations and calls theater APIs.
- Movie detail/show card loads movie data and showtimes.
- Showtime page selects a showtime for seat selection.
- Seat grid renders seat availability and creates the final booking.
- Booking summary maps API booking data into bill information.
- Profile page loads role-specific bookings and supports profile/password updates.
- Dashboard and the `Booking/` components provide admin CRUD for movies, locations, theaters, screens, showtimes, and seats.

### Services

Key services:

- `AuthService`: localStorage-based user, token, role, and login state.
- `UserService`: user CRUD and login.
- `AdminService`: admin CRUD and login.
- `MovieService`: movie retrieval and CRUD.
- `TheaterService`, `ScreenService`, `ShowtimeService`, `SeatService`: domain APIs.
- `BookingService`: booking creation and bill mapping.
- `ReviewService`: movie review operations.
- `LocationService`: database locations plus browser and Nominatim geolocation.

### Data model

`src/app/models/models.ts` contains frontend types for:

- `Movie`
- `Theater`
- `AppLocation`
- `Screen`
- `Seat`
- `Showtime`
- `Booking`
- `Review`

The frontend model is generally consistent with the API shape, but it mixes optional and required fields and does not share generated or runtime-validated schemas with the backend.

## 4. Backend architecture

### Startup and infrastructure

`Program.cs` registers:

- ASP.NET controllers
- Swagger
- permissive CORS
- MySQL DbContext
- JWT bearer authentication
- JSON cycle handling

It is a standard ASP.NET Core 8 setup, but several services are configured in development-only ways:

- CORS permits any origin, header, and method.
- Swagger is only enabled in development.
- HTTPS redirection is always enabled.
- Database and JWT settings are read from configuration.

### Database model

`AppDbContext` exposes:

- Movies
- Seats
- Screens
- Theaters
- Showtimes
- Admins
- Booking seats
- Users
- Bookings
- Locations
- Reviews

EF migrations demonstrate iterative schema changes, including poster URLs/data, genre conversion, rating changes, and admin association with bookings.

### Booking flow

`BookingController.CreateBooking`:

1. Requires a user or admin ID.
2. Starts a serializable database transaction.
3. Validates user/admin, showtime, and seats.
4. Checks that selected seats are not already booked.
5. Calculates the total from seat prices.
6. Inserts the booking and booking-seat rows.
7. Commits the transaction or rolls it back on failure.

This is the strongest consistency and concurrency logic in the application.

### API surface

The controllers provide CRUD and query operations for:

- Movies
- Movie recommendations and counts
- Theater and location
- Screens
- Seats
- Showtimes
- Bookings
- Booking seats
- Users
- Admins
- Reviews

## 5. Build and dependency findings

### Frontend build

Dependencies were restored successfully with `npm ci`.

The initial dependency issue was because `node_modules` was absent. After restore, development compilation succeeds, while `npm run build` fails on production budgets:

- Seat grid component CSS exceeds the 4.10 kB error budget.
- Show card component CSS exceeds the 4.10 kB error budget.
- Dashboard CSS exceeds the 4.10 kB error budget.
- Profile CSS exceeds the 4.10 kB error budget.
- The initial bundle also exceeds 512 kB warning budget.

Additional component CSS files exceed the warning budget. These are build-policy failures, not necessarily Angular TypeScript failures.

### Frontend dependency health

`npm ci` reported **95 vulnerabilities** in the dependency tree: 7 low, 45 moderate, 37 high, and 6 critical. This should be reviewed with `npm audit` before release; avoid a forced major-version upgrade without testing.

### Backend build

`dotnet build dotnet-movie-api.csproj` now succeeds with 8 existing nullability warnings. It previously failed with 30 errors caused by:

- `basic/basic/Program.cs` and the API's `Program.cs` are both top-level compilation units.
- Generated `obj` and assembly metadata under nested projects are included.
- Legacy .NET Framework projects under `Hello/` and `basics/` contribute duplicate assembly attributes and generated sources.

The main API project now excludes the nested demo project trees and generated sources. The demo projects should still be moved outside the API project root or removed. Runtime API verification was blocked by Windows Application Control preventing the rebuilt assembly from loading.

## 6. Security and privacy findings

### Critical

- Development DB and JWT secrets were removed from `appsettings.Development.json` and moved to local .NET user-secrets. Production needs its own managed secrets and credentials should be rotated before deployment.

### High

- CORS is restricted to local development origins. Production must configure the exact frontend origins.
- Account endpoints validate roles and ownership. Booking identity is derived from JWT claims, and review authorship is not accepted from request data.
- Movie, theater, screen, seat, showtime, and location browse GET operations are explicitly anonymous; management writes require admin authorization.
- Existing generated tokens must be refreshed after signing-key rotation.
- Password updates now verify the current password before BCrypt rehashing and storing the new salted password.
- Account emails are normalized, checked across user/admin tables, and have a unique-index migration prepared; the migration has not yet been applied.
- Booking collection and admin booking reads require admin access; individual booking reads require the owner or admin.

### Medium

- JWTs are stored in localStorage, exposing them to XSS.
- The auth guard trusts role and login state in localStorage.
- Role may exist in two storage locations: `AuthService` and direct login component writes.
- Most API exceptions expose raw internal exception messages.
- The bulk movie importer downloads arbitrary poster URLs using `HttpClient` without restricting hosts or size.
- Uploaded image endpoints lack apparent file-type and size validation.
- Debug logging includes user objects or API response details in some components.
- Browser geolocation and Nominatim are external network operations without a privacy policy or clear consent UX.
- Server-side authorization changes compile but require runtime checks in an environment where Windows Application Control permits the API assembly to execute.

### Low

- The application uses alerts rather than centralized, accessible notifications.
- `console.log` statements should be removed from production builds.
- There is no request/response validation framework beyond basic model binding.

## 7. Functional correctness findings

### Potential bugs

- Screen deletion calls `/api/screens/{id}` from one frontend component, while the backend route is `/api/Screen/{id}`. Route casing may work, but the collection segment is wrong.
- Admin login response handling assumes the role field shape and then writes role separately.
- The user login response does not appear to include a role field, yet `AuthService.saveUser(res)` stores whatever is returned and the login component writes role separately.
- Movie update methods do not consistently update every field, notably poster URL fields in one JSON update path.
- Some controllers and routes have duplicate or misspelled names, such as `CinemaController`, `Theator`, `ScreenControllers`, and `recomened`.
- `Movie` and frontend `Movie` disagree on `description` and `duration`; the frontend supplies fields not present in the backend model.
- `BookingRequestDto.SeatIds` can be empty or duplicate, and there is no explicit empty-seat validation before a booking.
- `UserController.UpdateUser` hashes whatever password is supplied, making partial updates unable to preserve an existing password.
- Booking bill mapping assumes nested showtime, movie, screen, theater, and seats exist.
- Location page filtering and geolocation have fallback behavior that may use stale or approximate addresses.
- Several `.spec.ts` files exist, but test logic is likely shallow or not end-to-end. The current build did not execute tests.

### Consistency and naming

The codebase contains both singular and misspelled domain names:

- `Theator` / `Theater`
- `ConamaController` / `CinemaController`
- `recomened`
- `dasboard`
- `Databace`
- `chinemas`

These do not prevent compilation, but they increase maintenance cost and make API/UI contracts unclear.

## 8. Persona and UI assessment

The tagged persona document requires:

- Near-black oxblood surfaces
- Gold and bronze light/shadow system
- Upper-left light direction
- restrained double borders and engraving details
- condensed slab/display typography and restrained period serif
- paper-white reserved for ticket details
- second design option: oxblood high-impact areas with paper surfaces for long-form content

The current global stylesheet does not follow this direction:

- Uses `#0f172a` indigo instead of oxblood
- Uses indigo/slate card surfaces
- Uses blue/purple primary colors and rose accent
- Uses glass effects and rounded 16 px cards
- Uses Outfit, not the requested period/display typography
- Uses a generic modern SaaS visual language

This is a major gap. The implementation should migrate to the persona tokens and treatment before a final visual pass. The backend functionality can remain largely unchanged while the Angular styles are rebuilt around the new design language.

## 9. Recommended build stabilization

### Backend

1. Remove or relocate `Hello/`, `basic/`, `basics/`, and generated `bin`/`obj` directories outside the API project tree.
2. Correct `dotnet-movie-api.csproj` compile boundaries if demo projects must remain.
3. Convert top-level entry files in demo projects to class-based entry points or separate solutions.
4. Remove stale `WeatherForecastController` and unrelated test endpoints from production.
5. Add integration tests that start only the API project and use a test database.

### Frontend

1. Replace repeated localhost URLs with Angular environment configuration.
2. Raise only justified bundle/CSS budgets or split large components.
3. Extract large dashboard and profile inline logic into focused components/services.
4. Centralize authentication headers and error handling with an HTTP interceptor.
5. Remove duplicate bootstrap provider setup and unused component imports.
6. Add route guards for profile and booking flows as appropriate.
7. Run unit tests and an actual browser smoke test after build stabilization.

## 10. Recommended implementation priorities

**Priority 1 - Make the applications buildable**

- Fix backend project boundaries.
- Resolve Angular CSS budget failures.
- Remove generated artifacts from source control.

**Priority 2 - Secure the API**

- Move secrets out of configuration.
- Restrict CORS.
- Add server authorization to every protected operation.
- Derive the authenticated identity from JWT claims instead of trusting client IDs.
- Validate uploaded media and outbound URL imports.

**Priority 3 - Stabilize contracts**

- Align movie, user, booking, theater, screen, and seat DTOs.
- Standardize route names and remove typo-based endpoints.
- Add validation and consistent API error responses.
- Replace raw exceptions with logged server errors.

**Priority 4 - Apply the persona**

- Replace the global indigo theme with the oxblood/gold token system.
- Introduce the upper-left light, gold linework, and restrained ornament.
- Use paper surfaces for long-form reading and dark poster surfaces for high-impact sections.
- Simplify ornament and linework below 400 px.

**Priority 5 - Improve quality**

- Add focused unit and integration tests for auth, booking conflicts, seat availability, and role protection.
- Add a production build/test workflow.
- Review and remediate dependency vulnerabilities.
