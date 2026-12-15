using dotnet_movie_api.Contracts;
using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.EntityFrameworkCore;

namespace dotnet_movie_api.Services;

public sealed class ScreenCatalogService : IScreenCatalogService
{
    private readonly AppDbContext _context;

    public ScreenCatalogService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<ScreenResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var screens = await QueryScreens()
            .OrderBy(screen => screen.Theater!.Name)
            .ThenBy(screen => screen.Name)
            .ToListAsync(cancellationToken);
        return screens.Select(ToResponse).ToList();
    }

    public async Task<ScreenDetailsResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var screen = await QueryScreens()
            .Include(item => item.Seats)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return screen is null ? null : ToDetailsResponse(screen);
    }

    public async Task<IReadOnlyList<ScreenResponse>> GetByTheaterAsync(
        int theaterId,
        CancellationToken cancellationToken)
    {
        var screens = await QueryScreens()
            .Where(screen => screen.TheaterId == theaterId)
            .OrderBy(screen => screen.Name)
            .ToListAsync(cancellationToken);
        return screens.Select(ToResponse).ToList();
    }

    public Task<int> GetCountAsync(CancellationToken cancellationToken) =>
        _context.Screens.CountAsync(cancellationToken);

    public async Task<ScreenDetailsResponse> CreateAsync(
        CreateScreenRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureTheaterExistsAsync(request.TheaterId, cancellationToken);
        await EnsureNameAvailableAsync(request.Name, request.TheaterId, null, cancellationToken);

        var screen = new Screen
        {
            Name = request.Name.Trim(),
            Capacity = request.Capacity,
            ScreenType = request.ScreenType.Trim(),
            LayoutStyle = "Rectangular",
            TheaterId = request.TheaterId
        };

        _context.Screens.Add(screen);
        await _context.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(screen.Id, cancellationToken)
            ?? throw new InvalidOperationException("The created screen could not be loaded.");
    }

    public async Task<ScreenDetailsResponse?> UpdateAsync(
        int id,
        UpdateScreenRequest request,
        CancellationToken cancellationToken)
    {
        var screen = await _context.Screens
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (screen is null)
            return null;

        await EnsureTheaterExistsAsync(request.TheaterId, cancellationToken);
        await EnsureNameAvailableAsync(request.Name, request.TheaterId, id, cancellationToken);

        var existingSeatCount = await _context.Seats.CountAsync(
            seat => seat.ScreenId == id,
            cancellationToken);
        if (request.Capacity < existingSeatCount)
            throw new CatalogConflictException(
                $"Capacity cannot be lower than the {existingSeatCount} seats already configured.");

        if (screen.TheaterId != request.TheaterId)
        {
            var hasSeats = await _context.Seats.AnyAsync(
                seat => seat.ScreenId == id,
                cancellationToken);
            var hasShowtimes = await _context.Showtimes.AnyAsync(
                showtime => showtime.ScreenId == id,
                cancellationToken);
            if (hasSeats || hasShowtimes)
                throw new CatalogConflictException("A screen with seats or shows cannot be moved to another theater.");
        }

        screen.Name = request.Name.Trim();
        screen.Capacity = request.Capacity;
        screen.ScreenType = request.ScreenType.Trim();
        screen.LayoutStyle = "Rectangular";
        screen.TheaterId = request.TheaterId;
        await _context.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<CatalogDeleteStatus> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var screen = await _context.Screens
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (screen is null)
            return CatalogDeleteStatus.NotFound;

        var hasSeats = await _context.Seats.AnyAsync(seat => seat.ScreenId == id, cancellationToken);
        var hasShowtimes = await _context.Showtimes.AnyAsync(showtime => showtime.ScreenId == id, cancellationToken);
        if (hasSeats || hasShowtimes)
            return CatalogDeleteStatus.InUse;

        _context.Screens.Remove(screen);
        await _context.SaveChangesAsync(cancellationToken);
        return CatalogDeleteStatus.Deleted;
    }

    private IQueryable<Screen> QueryScreens() =>
        _context.Screens
            .AsNoTracking()
            .Include(screen => screen.Theater)
            .ThenInclude(theater => theater!.Location);

    private async Task EnsureTheaterExistsAsync(int theaterId, CancellationToken cancellationToken)
    {
        var exists = await _context.Theaters.AnyAsync(
            theater => theater.Id == theaterId,
            cancellationToken);
        if (!exists)
            throw new CatalogValidationException("Choose a valid theater.");
    }

    private async Task EnsureNameAvailableAsync(
        string name,
        int theaterId,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var names = await _context.Screens
            .AsNoTracking()
            .Where(screen => screen.TheaterId == theaterId && screen.Id != excludedId)
            .Select(screen => screen.Name)
            .ToListAsync(cancellationToken);

        if (names.Any(existing => string.Equals(
            existing.Trim(),
            name.Trim(),
            StringComparison.OrdinalIgnoreCase)))
            throw new CatalogConflictException("A screen with this name already exists in the theater.");
    }

    private static ScreenResponse ToResponse(Screen screen) => new(
        screen.Id,
        screen.Name,
        screen.Capacity,
        screen.ScreenType,
        screen.LayoutStyle,
        screen.TheaterId,
        screen.Theater?.Name ?? string.Empty,
        screen.Theater?.LocationId,
        screen.Theater?.Location?.city,
        screen.Theater?.Location?.State);

    private static ScreenDetailsResponse ToDetailsResponse(Screen screen)
    {
        var summary = ToResponse(screen);
        var seats = screen.Seats
            .OrderBy(seat => seat.Row)
            .ThenBy(seat => seat.Number)
            .Select(seat => new ScreenSeatResponse(
                seat.Id,
                seat.Row,
                seat.Number,
                seat.SeatType,
                seat.Price,
                seat.ScreenId))
            .ToList();

        return new ScreenDetailsResponse(
            summary.Id,
            summary.Name,
            summary.Capacity,
            summary.ScreenType,
            summary.LayoutStyle,
            summary.TheaterId,
            summary.TheaterName,
            summary.LocationId,
            summary.City,
            summary.State,
            seats);
    }
}
