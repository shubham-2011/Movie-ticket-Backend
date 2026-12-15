using dotnet_movie_api.Contracts;

namespace dotnet_movie_api.Services;

public interface IScreenCatalogService
{
    Task<IReadOnlyList<ScreenResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task<ScreenDetailsResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ScreenResponse>> GetByTheaterAsync(
        int theaterId,
        CancellationToken cancellationToken);
    Task<int> GetCountAsync(CancellationToken cancellationToken);
    Task<ScreenDetailsResponse> CreateAsync(CreateScreenRequest request, CancellationToken cancellationToken);
    Task<ScreenDetailsResponse?> UpdateAsync(
        int id,
        UpdateScreenRequest request,
        CancellationToken cancellationToken);
    Task<CatalogDeleteStatus> DeleteAsync(int id, CancellationToken cancellationToken);
}
