using dotnet_movie_api.Contracts;
using dotnet_movie_api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnet_movie_api.Controllers;

[ApiController]
[Authorize(Roles = "admin")]
[Route("api/[controller]")]
public class TheaterController : ControllerBase
{
    private readonly ITheaterCatalogService _service;

    public TheaterController(ITheaterCatalogService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<TheaterResponse>>> GetTheaters(
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(cancellationToken));

    [HttpGet("theator-count")]
    [AllowAnonymous]
    public async Task<IActionResult> GetTheaterCount(CancellationToken cancellationToken) =>
        Ok((await _service.GetCountAsync(cancellationToken)).ToString());

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<TheaterResponse>> GetTheater(
        int id,
        CancellationToken cancellationToken)
    {
        var theater = await _service.GetByIdAsync(id, cancellationToken);
        return theater is null ? NotFound() : Ok(theater);
    }

    [HttpGet("by-location/{locationId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<TheaterResponse>>> GetByLocation(
        int locationId,
        CancellationToken cancellationToken)
    {
        var theaters = await _service.GetByLocationAsync(locationId, cancellationToken);
        return theaters.Count == 0 ? NotFound("No theaters found") : Ok(theaters);
    }

    [HttpPost]
    public async Task<ActionResult<TheaterResponse>> CreateTheater(
        CreateTheaterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var theater = await _service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetTheater), new { id = theater.Id }, theater);
        }
        catch (CatalogValidationException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid theater details",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Theater already exists",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTheater(
        int id,
        UpdateTheaterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var theater = await _service.UpdateAsync(id, request, cancellationToken);
            return theater is null ? NotFound() : Ok(theater);
        }
        catch (CatalogValidationException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid theater details",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Theater already exists",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTheater(int id, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteAsync(id, cancellationToken);
        return result switch
        {
            CatalogDeleteStatus.NotFound => NotFound(),
            CatalogDeleteStatus.InUse => Conflict(new ProblemDetails
            {
                Title = "Theater is in use",
                Detail = "Remove its screens before deleting this theater.",
                Status = StatusCodes.Status409Conflict
            }),
            _ => NoContent()
        };
    }
}
