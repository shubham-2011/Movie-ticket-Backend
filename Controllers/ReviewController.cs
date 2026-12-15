using dotnet_movie_api.Databace;
using dotnet_movie_api.Module;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace dotnet_movie_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReviewController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReviewController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("movie/{movieId}")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<object>>> GetMovieReviews(int movieId)
        {
            return await _context.Reviews
                .Where(r => r.MovieId == movieId)
                .Include(r => r.User)
                .Include(r => r.Admin)
                .Select(r => new {
                    r.Id,
                    r.Rating,
                    r.Comment,
                    r.CreatedAt,
                    r.UserId,
                    r.AdminId,
                    UserName = r.User != null ? r.User.Name : (r.Admin != null ? r.Admin.Name : "Anonymous")
                })
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<object>> PostReview(ReviewRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!int.TryParse(User.FindFirst("id")?.Value, out var actorId))
                return Forbid();

            var movieExists = await _context.Movies.AnyAsync(movie => movie.Id == request.MovieId);
            if (!movieExists)
                return NotFound("Movie not found.");

            var isAdmin = User.IsInRole("admin");
            var existingReview = await _context.Reviews.FirstOrDefaultAsync(review =>
                review.MovieId == request.MovieId &&
                (isAdmin ? review.AdminId == actorId : review.UserId == actorId));

            if (existingReview != null)
            {
                existingReview.Rating = request.Rating;
                existingReview.Comment = request.Comment;
            }
            else
            {
                var review = new Review
                {
                    MovieId = request.MovieId,
                    Rating = request.Rating,
                    Comment = request.Comment,
                    UserId = isAdmin ? null : actorId,
                    AdminId = isAdmin ? actorId : null
                };
                _context.Reviews.Add(review);
                existingReview = review;
            }

            await _context.SaveChangesAsync();

            await UpdateMovieRating(request.MovieId);

            return Ok(new
            {
                existingReview.Id,
                existingReview.MovieId,
                existingReview.Rating,
                existingReview.Comment,
                existingReview.CreatedAt,
                existingReview.UserId,
                existingReview.AdminId
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("admin") &&
                User.FindFirst("id")?.Value != review.UserId?.ToString())
                return Forbid();

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            await UpdateMovieRating(review.MovieId);

            return NoContent();
        }

        private async Task UpdateMovieRating(int movieId)
        {
            var ratings = await _context.Reviews
                .Where(review => review.MovieId == movieId)
                .Select(review => review.Rating)
                .ToListAsync();

            var movie = await _context.Movies.FindAsync(movieId);
            if (movie == null)
                return;

            movie.Rating = ratings.Count == 0
                ? 0
                : Math.Round(ratings.Average(), 1);
            await _context.SaveChangesAsync();
        }
    }

    public class ReviewRequestDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int MovieId { get; set; }

        [System.ComponentModel.DataAnnotations.Range(1, 5)]
        public double Rating { get; set; }

        [System.ComponentModel.DataAnnotations.MaxLength(2000)]
        public string? Comment { get; set; }
    }
}
