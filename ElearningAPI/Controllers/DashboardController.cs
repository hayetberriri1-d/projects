using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ElearningAPI.Data;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin")]   // FIX: protéger le dashboard admin
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetStats()
        {
            try
            {
                var students = await _context.Students.ToListAsync();
                var teachers = await _context.Teachers.ToListAsync();
                var courses  = await _context.Courses.ToListAsync();

                var activeUsers =
                    students.Count(s => s.Status == "active") +
                    teachers.Count(t => t.Status == "active");

                var topStudents = students
                    .OrderByDescending(s => s.Progress)
                    .Take(3)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Email,
                        s.Progress,
                        s.Status
                    })
                    .ToList();

                var recentActivities = new List<object>
                {
                    new
                    {
                        id = 1,
                        title = "Nouveaux étudiants",
                        description = $"{students.Count} étudiants enregistrés",
                        time = "Maintenant",
                        type = "student"
                    },
                    new
                    {
                        id = 2,
                        title = "Cours disponibles",
                        description = $"{courses.Count} cours dans la plateforme",
                        time = "Maintenant",
                        type = "course"
                    },
                    new
                    {
                        id = 3,
                        title = "Enseignants actifs",
                        description = $"{teachers.Count(t => t.Status == "active")} enseignants actifs",
                        time = "Maintenant",
                        type = "teacher"
                    }
                };

                return Ok(new
                {
                    students = students.Count,
                    teachers = teachers.Count,
                    courses  = courses.Count,
                    activeUsers,
                    topStudents,
                    recentActivities
                });
            }
            catch (Exception ex)
            {
                // FIX: retourner 500 avec message lisible au lieu de planter silencieusement
                return StatusCode(500, new { message = "Erreur serveur dashboard", detail = ex.Message });
            }
        }
    }
}