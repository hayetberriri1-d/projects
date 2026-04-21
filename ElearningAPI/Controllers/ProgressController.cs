using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/progress")]
    [Authorize]
    public class ProgressController : ControllerBase
    {
        private readonly IProgressService _svc;

        public ProgressController(IProgressService svc) => _svc = svc;

        [HttpGet("courses")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetAll()
            => Ok(await _svc.GetAllProgressAsync(GetUserId()));

        [HttpGet("courses/{courseId}")]
        public async Task<IActionResult> GetByCourse(int courseId)
        {
            var r = await _svc.GetCourseProgressAsync(GetUserId(), courseId);
            return r == null ? NotFound(new { message = "Non inscrit à ce cours" }) : Ok(r);
        }

        [HttpPut("lessons")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Update([FromBody] UpdateLessonProgressDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            return Ok(await _svc.UpdateLessonProgressAsync(GetUserId(), dto));
        }

        [HttpPost("lessons/{lessonId}/complete")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Complete(int lessonId)
        {
            await _svc.MarkLessonCompleteAsync(GetUserId(), lessonId);
            return Ok(new { message = "Leçon marquée comme terminée" });
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}