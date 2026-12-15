using dotnet_movie_api.Contracts;
using dotnet_movie_api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnet_movie_api.Controllers;

[ApiController]
[Authorize(Roles = "admin")]
[Route("api/[controller]")]
public class LocationController : ControllerBase
{
    private readonly ILocationCatalogService _service;

    public LocationController(ILocationCatalogService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<LocationResponse>>> GetLocations(
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<LocationResponse>> GetLocation(
        int id,
        CancellationToken cancellationToken)
    {
        var location = await _service.GetByIdAsync(id, cancellationToken);
        return location is null ? NotFound() : Ok(location);
    }

    [HttpPost]
    public async Task<ActionResult<LocationResponse>> PostLocation(
        CreateLocationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var location = await _service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetLocation), new { id = location.Id }, location);
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "City already exists",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpPost("bulk")]
    public async Task<ActionResult<IEnumerable<LocationResponse>>> PostLocations(
        IReadOnlyList<CreateLocationRequest> requests,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.CreateManyAsync(requests, cancellationToken));
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate city",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> PutLocation(
        int id,
        UpdateLocationRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var location = await _service.UpdateAsync(id, request, cancellationToken);
            return location is null ? NotFound() : Ok(location);
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate city",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteLocation(int id, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteAsync(id, cancellationToken);
        return result switch
        {
            CatalogDeleteStatus.NotFound => NotFound(),
            CatalogDeleteStatus.InUse => Conflict(new ProblemDetails
            {
                Title = "City is in use",
                Detail = "Move or remove its theaters before deleting this city.",
                Status = StatusCodes.Status409Conflict
            }),
            _ => NoContent()
        };
    }
}
