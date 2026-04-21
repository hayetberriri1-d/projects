using ElearningAPI.Data;
using ElearningAPI.Models;
using ElearningAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly EmailService _emailService;
        private readonly AppDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher;

        public AuthController(AppDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
            _passwordHasher = new PasswordHasher<User>();
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Email et mot de passe requis");
            }

            var normalizedEmail = request.Email.Trim().ToLower();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user == null)
                return Unauthorized("Email ou mot de passe incorrect");

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

            if (result == PasswordVerificationResult.Failed)
                return Unauthorized("Email ou mot de passe incorrect");

            var token = GenerateJwtToken(user);

            Student? student = null;
            Teacher? teacher = null;

            if (user.Role == "student")
            {
                student = await _context.Students
                    .FirstOrDefaultAsync(s => s.UserId == user.Id);
            }
            else if (user.Role == "teacher")
            {
                teacher = await _context.Teachers
                    .FirstOrDefaultAsync(t => t.UserId == user.Id);
            }

            return Ok(new
            {
                token,
                role = user.Role,
                email = user.Email,
                name = user.Name,
                userId = user.Id,
                studentId = student?.Id,
                teacherId = teacher?.Id
            });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (request == null)
                return BadRequest("Requête invalide");

            if (string.IsNullOrWhiteSpace(request.Name) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password) ||
                string.IsNullOrWhiteSpace(request.Role))
            {
                return BadRequest("Tous les champs sont obligatoires");
            }

            var normalizedEmail = request.Email.Trim().ToLower();
            var normalizedRole = request.Role.Trim().ToLower();

            if (normalizedRole != "admin" &&
                normalizedRole != "teacher" &&
                normalizedRole != "student")
            {
                return BadRequest("Rôle invalide");
            }

            var existingUser = await _context.Users
                .AnyAsync(u => u.Email.ToLower() == normalizedEmail);

            if (existingUser)
                return BadRequest("Email déjà utilisé");

            var newUser = new User
            {
                Name = request.Name.Trim(),
                Email = normalizedEmail,
                Role = normalizedRole
            };

            newUser.PasswordHash = _passwordHasher.HashPassword(newUser, request.Password);

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            Student? createdStudent = null;
            Teacher? createdTeacher = null;

            if (newUser.Role == "student")
            {
                createdStudent = new Student
                {
                    Name = newUser.Name,
                    Email = newUser.Email,
                    Level = "beginner",
                    Plan = "free",
                    Progress = 0,
                    Status = "active",
                    UserId = newUser.Id
                };

                _context.Students.Add(createdStudent);
                await _context.SaveChangesAsync();
            }
            else if (newUser.Role == "teacher")
            {
                createdTeacher = new Teacher
                {
                    Name = newUser.Name,
                    Email = newUser.Email,
                    Subject = "Non défini",
                    Status = "active",
                    Experience = 0,
                    UserId = newUser.Id
                };

                _context.Teachers.Add(createdTeacher);
                await _context.SaveChangesAsync();
            }

            return Ok(new
            {
                message = "Inscription réussie !",
                user = new
                {
                    newUser.Id,
                    newUser.Name,
                    newUser.Email,
                    newUser.Role
                },
                student = createdStudent == null ? null : new
                {
                    createdStudent.Id,
                    createdStudent.Name,
                    createdStudent.Email,
                    createdStudent.Level,
                    createdStudent.Plan,
                    createdStudent.Progress,
                    createdStudent.Status,
                    createdStudent.UserId
                },
                teacher = createdTeacher == null ? null : new
                {
                    createdTeacher.Id,
                    createdTeacher.Name,
                    createdTeacher.Email,
                    createdTeacher.Subject,
                    createdTeacher.Status,
                    createdTeacher.Experience,
                    createdTeacher.UserId
                }
            });
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userIdClaim))
                return Unauthorized("Utilisateur non authentifié");

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Identifiant utilisateur invalide");

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return NotFound("Utilisateur introuvable");

            Student? student = null;
            Teacher? teacher = null;

            if (user.Role == "student")
            {
                student = await _context.Students
                    .FirstOrDefaultAsync(s => s.UserId == user.Id);
            }
            else if (user.Role == "teacher")
            {
                teacher = await _context.Teachers
                    .FirstOrDefaultAsync(t => t.UserId == user.Id);
            }

            return Ok(new
            {
                user = new
                {
                    user.Id,
                    user.Name,
                    user.Email,
                    user.Role,
                    user.CreatedAt
                },
                student = student == null ? null : new
                {
                    student.Id,
                    student.Name,
                    student.Email,
                    student.Level,
                    student.Plan,
                    student.Progress,
                    student.Status,
                    student.UserId
                },
                teacher = teacher == null ? null : new
                {
                    teacher.Id,
                    teacher.Name,
                    teacher.Email,
                    teacher.Subject,
                    teacher.Status,
                    teacher.Experience,
                    teacher.UserId
                }
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email requis");

            var normalizedEmail = request.Email.Trim().ToLower();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (user == null)
            {
                return Ok(new { message = "Si cet email existe, un lien a été envoyé." });
            }

            string resetToken = Guid.NewGuid().ToString();
            string resetLink = $"http://localhost:3000/reset-password?token={resetToken}";

            await _emailService.SendEmailAsync(
                user.Email,
                "Réinitialisation du mot de passe",
                $"Cliquez sur ce lien pour réinitialiser votre mot de passe : {resetLink}"
            );

            return Ok(new { message = "Lien de réinitialisation envoyé par email" });
        }

        private string GenerateJwtToken(User user)
        {
            var key = Encoding.UTF8.GetBytes("MaCleSecreteSuperSecurisee1234567890!");
            var creds = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256
            );

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToLower())
            };

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }
}