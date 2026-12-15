using dotnet_movie_api.Contracts;

namespace dotnet_movie_api.Services;

public interface ITheaterCatalogService
{
    Task<IReadOnlyList<TheaterResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<TheaterResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<TheaterResponse>> GetByLocationAsync(
        int locationId,
        CancellationToken cancellationToken);
    Task<int> GetCountAsync(CancellationToken cancellationToken);
    Task<TheaterResponse> CreateAsync(CreateTheaterRequest request, CancellationToken cancellationToken);
    Task<TheaterResponse?> UpdateAsync(
        int id,
        UpdateTheaterRequest request,
        CancellationToken cancellationToken);
    Task<CatalogDeleteStatus> DeleteAsync(int id, CancellationToken cancellationToken);
}
