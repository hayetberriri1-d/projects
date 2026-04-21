using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        [Authorize]
        [HttpGet]
        public IActionResult GetUser()
        {
            var email = User.FindFirstValue(ClaimTypes.Name);
            var role = User.FindFirstValue(ClaimTypes.Role);

            if (string.IsNullOrWhiteSpace(email))
            {
                return Unauthorized(new { message = "Utilisateur non authentifié" });
            }

            return Ok(new
            {
                Name = email.Split('@')[0],
                Email = email,
                Role = role
            });
        }

        [Authorize(Roles = "admin")]
        [HttpGet("admin")]
        public IActionResult GetAdminData()
        {
            return Ok(new { Message = "Contenu réservé aux admins" });
        }

        [Authorize(Roles = "teacher,admin")]
        [HttpGet("teacher")]
        public IActionResult GetTeacherData()
        {
            return Ok(new { Message = "Contenu réservé aux enseignants" });
        }
[Authorize(Roles = "teacher,admin")]
[HttpGet("student")]
public IActionResult GetStudentData()
{
    return Ok(new { Message = "Contenu réservé aux étudiants" });
}
    }
}