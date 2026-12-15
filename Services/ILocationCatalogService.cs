using dotnet_movie_api.Contracts;

namespace dotnet_movie_api.Services;

public interface ILocationCatalogService
{
    Task<IReadOnlyList<LocationResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<LocationResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<LocationResponse> CreateAsync(CreateLocationRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<LocationResponse>> CreateManyAsync(
        IReadOnlyList<CreateLocationRequest> requests,
        CancellationToken cancellationToken);
    Task<LocationResponse?> UpdateAsync(
        int id,
        UpdateLocationRequest request,
        CancellationToken cancellationToken);
    Task<CatalogDeleteStatus> DeleteAsync(int id, CancellationToken cancellationToken);
}
