using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/recommendations")]
    [Authorize]
    public class RecommendationsController : ControllerBase
    {
        private readonly IRecommendationService _svc;

        public RecommendationsController(IRecommendationService svc)
        {
            _svc = svc;
        }

        [HttpGet("me")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetMine([FromQuery] int count = 10)
            => Ok(await _svc.GetRecommendationsAsync(GetUserId(), Math.Min(count, 50)));

        [HttpGet("trending")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTrending([FromQuery] int count = 10)
            => Ok(await _svc.GetTrendingCoursesAsync(Math.Min(count, 30)));

        [HttpGet("similar/{courseId}")]
        public async Task<IActionResult> GetSimilar(int courseId, [FromQuery] int count = 5)
            => Ok(await _svc.GetSimilarCoursesAsync(courseId, count));

        [HttpGet("learning-paths")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetPaths()
            => Ok(await _svc.GetLearningPathsAsync(GetUserId()));

        [HttpGet("my-profile")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetProfile()
            => Ok(await _svc.GetStudentInterestProfileAsync(GetUserId()));

        [HttpPost("track")]
        public async Task<IActionResult> Track([FromBody] TrackBehaviorDto dto)
        {
            await _svc.TrackBehaviorAsync(GetUserId(), dto);
            return Ok(new { message = "Comportement enregistré" });
        }

        private int GetUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
    }
}