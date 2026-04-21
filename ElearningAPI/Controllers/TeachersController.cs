using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ElearningAPI.Data;
using ElearningAPI.Models;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeachersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TeachersController(AppDbContext context)
        {
            _context = context;
        }

        // ================= GET ALL =================
        [HttpGet]
        public async Task<IActionResult> GetTeachers()
        {
            var teachers = await _context.Teachers.ToListAsync();
            return Ok(teachers);
        }

        // ================= GET BY ID (IMPORTANT FIX) =================
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetTeacher(int id)
        {
            var teacher = await _context.Teachers.FindAsync(id);

            if (teacher == null)
                return NotFound(new { message = "Enseignant introuvable" });

            return Ok(teacher);
        }

        // ================= DASHBOARD (FIX ERROR 400) =================
        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var teachers = await _context.Teachers.ToListAsync();
            var studentsCount = await _context.Students.CountAsync();

            return Ok(new
            {
                totalTeachers = teachers.Count,
                activeTeachers = teachers.Count(t => t.Status == "active"),
                studentsCount
            });
        }

        // ================= CREATE =================
        [HttpPost]
        public async Task<IActionResult> Create(Teacher teacher)
        {
            _context.Teachers.Add(teacher);
            await _context.SaveChangesAsync();

            return Ok(teacher);
        }

        // ================= UPDATE =================
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, Teacher updated)
        {
            var teacher = await _context.Teachers.FindAsync(id);

            if (teacher == null)
                return NotFound(new { message = "Enseignant introuvable" });

            teacher.Name = updated.Name;
            teacher.Email = updated.Email;
            teacher.Subject = updated.Subject;
            teacher.Status = updated.Status;
            teacher.Experience = updated.Experience;

            await _context.SaveChangesAsync();

            return Ok(teacher);
        }

        // ================= DELETE =================
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var teacher = await _context.Teachers.FindAsync(id);

            if (teacher == null)
                return NotFound(new { message = "Enseignant introuvable" });

            _context.Teachers.Remove(teacher);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Enseignant supprimé avec succès" });
        }
    }
}