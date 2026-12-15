using dotnet_movie_api.Contracts;
using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.EntityFrameworkCore;

namespace dotnet_movie_api.Services;

public sealed class LocationCatalogService : ILocationCatalogService
{
    private readonly AppDbContext _context;

    public LocationCatalogService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<LocationResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var locations = await _context.Locations
            .AsNoTracking()
            .OrderBy(location => location.State)
            .ThenBy(location => location.city)
            .ToListAsync(cancellationToken);

        return locations.Select(ToResponse).ToList();
    }

    public async Task<LocationResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var location = await _context.Locations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return location is null ? null : ToResponse(location);
    }

    public async Task<LocationResponse> CreateAsync(
        CreateLocationRequest request,
        CancellationToken cancellationToken)
    {
        var city = Normalize(request.City);
        var state = Normalize(request.State);
        var countryCode = NormalizeCountry(request.CountryCode);
        await EnsureUniqueAsync(city, state, countryCode, null, cancellationToken);

        var location = new Location
        {
            city = city,
            State = state,
            CountryCode = countryCode
        };

        _context.Locations.Add(location);
        await _context.SaveChangesAsync(cancellationToken);
        return ToResponse(location);
    }

    public async Task<IReadOnlyList<LocationResponse>> CreateManyAsync(
        IReadOnlyList<CreateLocationRequest> requests,
        CancellationToken cancellationToken)
    {
        var normalized = requests.Select(request => new
        {
            City = Normalize(request.City),
            State = Normalize(request.State),
            CountryCode = NormalizeCountry(request.CountryCode)
        }).ToList();

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in normalized)
        {
            var key = BuildKey(item.City, item.State, item.CountryCode);
            if (!keys.Add(key))
                throw new CatalogConflictException("The city already exists in this state and country.");

            await EnsureUniqueAsync(item.City, item.State, item.CountryCode, null, cancellationToken);
        }

        var locations = normalized.Select(item => new Location
        {
            city = item.City,
            State = item.State,
            CountryCode = item.CountryCode
        }).ToList();

        _context.Locations.AddRange(locations);
        await _context.SaveChangesAsync(cancellationToken);
        return locations.Select(ToResponse).ToList();
    }

    public async Task<LocationResponse?> UpdateAsync(
        int id,
        UpdateLocationRequest request,
        CancellationToken cancellationToken)
    {
        var location = await _context.Locations
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (location is null)
            return null;

        var city = Normalize(request.City);
        var state = Normalize(request.State);
        var countryCode = NormalizeCountry(request.CountryCode);
        await EnsureUniqueAsync(city, state, countryCode, id, cancellationToken);

        location.city = city;
        location.State = state;
        location.CountryCode = countryCode;
        await _context.SaveChangesAsync(cancellationToken);
        return ToResponse(location);
    }

    public async Task<CatalogDeleteStatus> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var location = await _context.Locations
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (location is null)
            return CatalogDeleteStatus.NotFound;

        var isUsed = await _context.Theaters
            .AnyAsync(theater => theater.LocationId == id, cancellationToken);
        if (isUsed)
            return CatalogDeleteStatus.InUse;

        _context.Locations.Remove(location);
        await _context.SaveChangesAsync(cancellationToken);
        return CatalogDeleteStatus.Deleted;
    }

    private async Task EnsureUniqueAsync(
        string city,
        string state,
        string countryCode,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var locations = await _context.Locations
            .AsNoTracking()
            .Select(location => new
            {
                location.Id,
                location.city,
                location.State,
                location.CountryCode
            })
            .ToListAsync(cancellationToken);

        var duplicate = locations.Any(location =>
            location.Id != excludedId
            && string.Equals(location.city?.Trim(), city, StringComparison.OrdinalIgnoreCase)
            && string.Equals(location.State?.Trim(), state, StringComparison.OrdinalIgnoreCase)
            && string.Equals(location.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
            throw new CatalogConflictException("The city already exists in this state and country.");
    }

    private static string Normalize(string value) => value.Trim();
    private static string NormalizeCountry(string value) => value.Trim().ToUpperInvariant();
    private static string BuildKey(string city, string state, string countryCode) =>
        $"{city.Trim().ToUpperInvariant()}|{state.Trim().ToUpperInvariant()}|{countryCode}";

    private static LocationResponse ToResponse(Location location) => new(
        location.Id,
        location.city ?? string.Empty,
        location.State ?? string.Empty,
        location.CountryCode,
        location.location,
        location.Lat,
        location.Lng);
}
