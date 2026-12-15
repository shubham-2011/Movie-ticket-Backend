using dotnet_movie_api.Contracts;
using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.EntityFrameworkCore;

namespace dotnet_movie_api.Services;

public sealed class TheaterCatalogService : ITheaterCatalogService
{
    private readonly AppDbContext _context;

    public TheaterCatalogService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<TheaterResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var theaters = await _context.Theaters
            .AsNoTracking()
            .Include(theater => theater.Location)
            .OrderBy(theater => theater.Name)
            .ToListAsync(cancellationToken);

        return theaters.Select(ToResponse).ToList();
    }

    public async Task<TheaterResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var theater = await _context.Theaters
            .AsNoTracking()
            .Include(item => item.Location)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return theater is null ? null : ToResponse(theater);
    }

    public async Task<IReadOnlyList<TheaterResponse>> GetByLocationAsync(
        int locationId,
        CancellationToken cancellationToken)
    {
        var theaters = await _context.Theaters
            .AsNoTracking()
            .Include(theater => theater.Location)
            .Where(theater => theater.LocationId == locationId)
            .OrderBy(theater => theater.Name)
            .ToListAsync(cancellationToken);

        return theaters.Select(ToResponse).ToList();
    }

    public Task<int> GetCountAsync(CancellationToken cancellationToken) =>
        _context.Theaters.CountAsync(cancellationToken);

    public async Task<TheaterResponse> CreateAsync(
        CreateTheaterRequest request,
        CancellationToken cancellationToken)
    {
        ValidateCoordinates(request.Lat, request.Lng);
        var location = await _context.Locations
            .FirstOrDefaultAsync(item => item.Id == request.LocationId, cancellationToken);
        if (location is null)
            throw new CatalogValidationException("Choose a valid city.");

        await EnsurePlaceIdAvailableAsync(request.GooglePlaceId, null, cancellationToken);

        var theater = new Theater
        {
            Name = request.Name.Trim(),
            LocationId = request.LocationId,
            Location = location,
            FormattedAddress = request.FormattedAddress.Trim(),
            Locality = NormalizeOptional(request.Locality),
            PostalCode = NormalizeOptional(request.PostalCode),
            GooglePlaceId = NormalizeOptional(request.GooglePlaceId),
            Lat = request.Lat,
            Lng = request.Lng
        };

        _context.Theaters.Add(theater);
        await _context.SaveChangesAsync(cancellationToken);
        return ToResponse(theater);
    }

    public async Task<TheaterResponse?> UpdateAsync(
        int id,
        UpdateTheaterRequest request,
        CancellationToken cancellationToken)
    {
        ValidateCoordinates(request.Lat, request.Lng);

        var theater = await _context.Theaters
            .Include(item => item.Location)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (theater is null)
            return null;

        var location = await _context.Locations
            .FirstOrDefaultAsync(item => item.Id == request.LocationId, cancellationToken);
        if (location is null)
            throw new CatalogValidationException("Choose a valid city.");

        await EnsurePlaceIdAvailableAsync(request.GooglePlaceId, id, cancellationToken);

        theater.Name = request.Name.Trim();
        theater.LocationId = request.LocationId;
        theater.Location = location;
        theater.FormattedAddress = request.FormattedAddress.Trim();
        theater.Locality = NormalizeOptional(request.Locality);
        theater.PostalCode = NormalizeOptional(request.PostalCode);
        theater.GooglePlaceId = NormalizeOptional(request.GooglePlaceId);
        theater.Lat = request.Lat;
        theater.Lng = request.Lng;

        await _context.SaveChangesAsync(cancellationToken);
        return ToResponse(theater);
    }

    public async Task<CatalogDeleteStatus> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var theater = await _context.Theaters
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (theater is null)
            return CatalogDeleteStatus.NotFound;

        var hasScreens = await _context.Screens
            .AnyAsync(screen => screen.TheaterId == id, cancellationToken);
        if (hasScreens)
            return CatalogDeleteStatus.InUse;

        _context.Theaters.Remove(theater);
        await _context.SaveChangesAsync(cancellationToken);
        return CatalogDeleteStatus.Deleted;
    }

    private async Task EnsurePlaceIdAvailableAsync(
        string? placeId,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var normalizedPlaceId = NormalizeOptional(placeId);
        if (normalizedPlaceId is null)
            return;

        var duplicate = await _context.Theaters.AnyAsync(
            theater => theater.GooglePlaceId == normalizedPlaceId && theater.Id != excludedId,
            cancellationToken);
        if (duplicate)
            throw new CatalogConflictException("A theater with this Google place already exists.");
    }

    private static void ValidateCoordinates(double? latitude, double? longitude)
    {
        if (latitude.HasValue != longitude.HasValue)
            throw new CatalogValidationException("Enter both coordinates, or leave both empty.");
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static TheaterResponse ToResponse(Theater theater)
    {
        var location = theater.Location is null
            ? null
            : new LocationResponse(
                theater.Location.Id,
                theater.Location.city ?? string.Empty,
                theater.Location.State ?? string.Empty,
                theater.Location.CountryCode,
                theater.Location.location,
                theater.Location.Lat,
                theater.Location.Lng);

        return new TheaterResponse(
            theater.Id,
            theater.Name,
            theater.LocationId,
            location,
            theater.FormattedAddress ?? theater.Location?.location,
            theater.Locality,
            theater.PostalCode,
            theater.GooglePlaceId,
            theater.Lat,
            theater.Lng);
    }
}
