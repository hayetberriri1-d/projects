using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ElearningAPI.Data;
using ElearningAPI.Models;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StudentsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetStudents()
        {
            var students = await _context.Students.ToListAsync();
            return Ok(students);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetStudent(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student == null)
                return NotFound(new { message = "Étudiant introuvable" });
            return Ok(student);
        }

        // FIX: POST /api/students crée aussi un User lié pour que l'étudiant puisse se connecter
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateStudentRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Email))
                return BadRequest(new { message = "L'email est obligatoire" });

            var normalizedEmail = req.Email.Trim().ToLower();

            // Créer ou récupérer le User
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail);
            if (user == null)
            {
                var hasher = new PasswordHasher<User>();
                user = new User
                {
                    Name  = req.Name ?? normalizedEmail,
                    Email = normalizedEmail,
                    Role  = "student"
                };
                // Mot de passe par défaut "Azerty123!" si non fourni
                var pwd = string.IsNullOrWhiteSpace(req.Password) ? "Azerty123!" : req.Password;
                user.PasswordHash = hasher.HashPassword(user, pwd);
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }

            // Vérifier si Student lié existe déjà
            var existing = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (existing != null)
                return Ok(existing);

            var student = new Student
            {
                Name     = req.Name ?? user.Name,
                Email    = normalizedEmail,
                Level    = string.IsNullOrWhiteSpace(req.Level) ? "débutant" : req.Level,
                Plan     = string.IsNullOrWhiteSpace(req.Plan) ? "free" : req.Plan,
                Status   = "active",
                Progress = 0,
                UserId   = user.Id   // FIX: lien vital pour les recommandations et le login
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync();
            return Ok(student);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Student updated)
        {
            var student = await _context.Students.FindAsync(id);
            if (student == null)
                return NotFound(new { message = "Étudiant introuvable" });

            student.Name     = updated.Name;
            student.Email    = updated.Email;
            student.Level    = updated.Level;
            student.Plan     = updated.Plan;
            student.Status   = updated.Status;
            student.Progress = updated.Progress;

            await _context.SaveChangesAsync();
            return Ok(student);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student == null)
                return NotFound(new { message = "Étudiant introuvable" });

            _context.Students.Remove(student);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Étudiant supprimé avec succès" });
        }
    }

    public class CreateStudentRequest
    {
        public string? Name     { get; set; }
        public string  Email    { get; set; } = "";
        public string? Password { get; set; }
        public string? Level    { get; set; }
        public string? Plan     { get; set; }
    }
}