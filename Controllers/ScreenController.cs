using dotnet_movie_api.Contracts;
using dotnet_movie_api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace dotnet_movie_api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize(Roles = "admin")]
public class ScreenController : ControllerBase
{
    private readonly IScreenCatalogService _service;

    public ScreenController(IScreenCatalogService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ScreenResponse>>> GetAll(
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ScreenDetailsResponse>> GetScreen(
        int id,
        CancellationToken cancellationToken)
    {
        var screen = await _service.GetByIdAsync(id, cancellationToken);
        return screen is null ? NotFound() : Ok(screen);
    }

    [HttpPost]
    public async Task<ActionResult<ScreenDetailsResponse>> Create(
        CreateScreenRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var screen = await _service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetScreen), new { id = screen.Id }, screen);
        }
        catch (CatalogValidationException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid screen details",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Screen conflict",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateScreen(
        int id,
        UpdateScreenRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var screen = await _service.UpdateAsync(id, request, cancellationToken);
            return screen is null ? NotFound() : Ok(screen);
        }
        catch (CatalogValidationException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid screen details",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (CatalogConflictException exception)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Screen conflict",
                Detail = exception.Message,
                Status = StatusCodes.Status409Conflict
            });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteScreen(int id, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteAsync(id, cancellationToken);
        return result switch
        {
            CatalogDeleteStatus.NotFound => NotFound(),
            CatalogDeleteStatus.InUse => Conflict(new ProblemDetails
            {
                Title = "Screen is in use",
                Detail = "Remove its seats and shows before deleting this screen.",
                Status = StatusCodes.Status409Conflict
            }),
            _ => NoContent()
        };
    }

    [HttpGet("by-theater/{theaterId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ScreenResponse>>> GetByTheater(
        int theaterId,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetByTheaterAsync(theaterId, cancellationToken));

    [HttpGet("count")]
    [AllowAnonymous]
    public async Task<int> GetCount(CancellationToken cancellationToken) =>
        await _service.GetCountAsync(cancellationToken);
}
