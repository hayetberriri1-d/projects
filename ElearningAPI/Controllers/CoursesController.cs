using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ElearningAPI.Data;
using ElearningAPI.Models;
using ElearningAPI.Services;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CoursesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IBehaviorService _behaviorService;
        private readonly ILogger<CoursesController> _logger;

        public CoursesController(
            AppDbContext context,
            IBehaviorService behaviorService,
            ILogger<CoursesController> logger)
        {
            _context = context;
            _behaviorService = behaviorService;
            _logger = logger;
        }

        // ================= GET ALL =================
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult> GetCourses([FromQuery] int? teacherId = null)
        {
            var query = _context.Courses.AsQueryable();

            // FIX: Filtre par teacher si teacherId fourni
            if (teacherId.HasValue && teacherId.Value > 0)
                query = query.Where(c => c.TeacherId == teacherId.Value);

            var courses = await query
                .Select(c => new
                {
                    c.Id,
                    c.Title,
                    c.Description,
                    c.Level,
                    c.Category,
                    c.CourseType,
                    c.Price,
                    c.Status,
                    TeacherId = c.TeacherId ?? 0,
                    c.StudentsCount,
                    c.LessonsCount,
                    c.Progress,
                    c.ImageUrl,
                    c.ThumbnailUrl  // FIX: inclure l'image de couverture
                })
                .ToListAsync();

            return Ok(courses);
        }

        // ================= GET BY ID =================
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult> GetCourseById(int id)
        {
            var course = await _context.Courses
                .Where(c => c.Id == id)
                .Select(c => new
                {
                    c.Id,
                    c.Title,
                    c.Description,
                    c.Level,
                    c.Category,
                    c.CourseType,
                    c.Price,
                    c.Status,
                    TeacherId = c.TeacherId ?? 0,
                    c.StudentsCount,
                    c.LessonsCount,
                    c.Progress,
                    c.ImageUrl,
                    c.ThumbnailUrl  // FIX: inclure l'image de couverture
                })
                .FirstOrDefaultAsync();

            if (course == null)
                return NotFound(new { message = "Cours introuvable" });

            if (User.IsInRole("student"))
            {
                _logger.LogInformation("Tracking ViewCourse courseId={CourseId}", id);

                await _behaviorService.TrackAsync(
                    User,
                    BehaviorType.ViewCourse,
                    courseId: id
                );
            }

            return Ok(course);
        }

        // ================= CREATE =================
        [HttpPost]
        [Authorize(Roles = "admin,teacher")]
        public async Task<ActionResult> CreateCourse([FromBody] CreateCourseDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Données invalides" });

            if (string.IsNullOrWhiteSpace(dto.Title))
                return BadRequest(new { message = "Le titre est obligatoire" });

            if (string.IsNullOrWhiteSpace(dto.Description))
                return BadRequest(new { message = "La description est obligatoire" });

            int? teacherId = null;

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
                return Unauthorized(new { message = "Token invalide : userId introuvable" });

            if (User.IsInRole("teacher"))
            {
                var teacher = await _context.Teachers
                    .FirstOrDefaultAsync(t => t.UserId == userId);

                if (teacher == null)
                {
                    return BadRequest(new
                    {
                        message = "Aucun enseignant lié à cet utilisateur. Vérifie la table Teachers."
                    });
                }

                teacherId = teacher.Id;
            }

            var course = new Course
            {
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                Level = string.IsNullOrWhiteSpace(dto.Level) ? "débutant" : dto.Level.Trim(),
                Category = string.IsNullOrWhiteSpace(dto.Category) ? "Général" : dto.Category.Trim(),
                CourseType = string.IsNullOrWhiteSpace(dto.CourseType) ? "free" : dto.CourseType.Trim(),
                Price = dto.Price,
                Status = "draft",
                TeacherId = teacherId,
                StudentsCount = 0,
                LessonsCount = 0
            };

            _context.Courses.Add(course);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                course.Id,
                course.Title,
                course.Description,
                course.Level,
                course.Category,
                course.CourseType,
                course.Price,
                course.Status,
                TeacherId = course.TeacherId ?? 0,
                course.StudentsCount,
                course.LessonsCount,
                course.Progress
            });
        }

        // ================= UPDATE =================
        [HttpPut("{id}")]
        [Authorize(Roles = "admin,teacher")]
        public async Task<ActionResult> UpdateCourse(int id, [FromBody] Course updatedCourse)
        {
            if (updatedCourse == null)
                return BadRequest(new { message = "Données invalides" });

            var course = await _context.Courses.FindAsync(id);

            if (course == null)
                return NotFound(new { message = "Cours introuvable" });

            course.Title = updatedCourse.Title;
course.Description = updatedCourse.Description;
course.Level = updatedCourse.Level;
course.Category = updatedCourse.Category;
course.Price = updatedCourse.Price;
course.CourseType = updatedCourse.CourseType;
course.TeacherId = updatedCourse.TeacherId;
course.StudentsCount = updatedCourse.StudentsCount;
course.LessonsCount = updatedCourse.LessonsCount;
course.Progress = updatedCourse.Progress;
            course.Status = string.IsNullOrWhiteSpace(updatedCourse.Status)
                ? "active"
                : updatedCourse.Status.ToLower();
            // FIX: sauvegarder l'URL du PDF
            if (!string.IsNullOrWhiteSpace(updatedCourse.ImageUrl))
                course.ImageUrl = updatedCourse.ImageUrl;
            // FIX: sauvegarder la miniature du cours
            if (!string.IsNullOrWhiteSpace(updatedCourse.ThumbnailUrl))
                course.ThumbnailUrl = updatedCourse.ThumbnailUrl;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                course.Id,
                course.Title,
                course.Description,
                course.Level,
                course.Category,
                course.CourseType,
                course.Price,
                course.Status,
                TeacherId = course.TeacherId ?? 0,
                course.StudentsCount,
                course.LessonsCount,
                course.Progress,
                course.ImageUrl,
                course.ThumbnailUrl  // FIX: retourner la miniature
            });
        }

        // ================= DELETE =================
        [HttpDelete("{id}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            var course = await _context.Courses.FindAsync(id);

            if (course == null)
                return NotFound(new { message = "Cours introuvable" });

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Cours supprimé avec succès" });
        }
    }

    public class CreateCourseDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Level { get; set; }
        public string? Category { get; set; }
        public string? CourseType { get; set; }
        public decimal Price { get; set; }
    }
}