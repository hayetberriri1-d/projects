using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/courses/{courseId}/modules")]
    [Authorize]
    public class ModulesController : ControllerBase
    {
        private readonly IModuleService _svc;

        public ModulesController(IModuleService svc) => _svc = svc;

        [HttpGet]
        public async Task<IActionResult> GetAll(int courseId)
        {
            bool pubOnly = User.IsInRole("Student") || !(User.Identity?.IsAuthenticated ?? false);
            return Ok(await _svc.GetModulesAsync(courseId, pubOnly));
        }

        [HttpPost]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> Create(int courseId, [FromBody] CreateModuleDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            return Ok(await _svc.CreateModuleAsync(courseId, dto));
        }

        [HttpPut("{moduleId}")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> Update(int courseId, int moduleId, [FromBody] UpdateModuleDto dto)
        {
            var r = await _svc.UpdateModuleAsync(moduleId, dto);
            return r == null ? NotFound() : Ok(r);
        }

        [HttpDelete("{moduleId}")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> Delete(int courseId, int moduleId)
            => await _svc.DeleteModuleAsync(moduleId) ? Ok() : NotFound();

        [HttpPut("reorder")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> Reorder(int courseId, [FromBody] List<int> orderedIds)
        {
            await _svc.ReorderModulesAsync(courseId, orderedIds);
            return Ok();
        }

        [HttpPost("{moduleId}/lessons")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> AddLesson(int courseId, int moduleId, [FromBody] CreateLessonDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            return Ok(await _svc.AddLessonAsync(moduleId, dto));
        }

        [HttpPut("{moduleId}/lessons/{lessonId}")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> UpdateLesson(int courseId, int moduleId, int lessonId, [FromBody] UpdateLessonDto dto)
        {
            var r = await _svc.UpdateLessonAsync(lessonId, dto);
            return r == null ? NotFound() : Ok(r);
        }

        [HttpDelete("{moduleId}/lessons/{lessonId}")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> DeleteLesson(int courseId, int moduleId, int lessonId)
            => await _svc.DeleteLessonAsync(lessonId) ? Ok() : NotFound();

        [HttpPut("{moduleId}/lessons/reorder")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> ReorderLessons(int courseId, int moduleId, [FromBody] List<int> orderedIds)
        {
            await _svc.ReorderLessonsAsync(moduleId, orderedIds);
            return Ok();
        }
    }
}