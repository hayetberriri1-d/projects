using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "admin")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _svc;

        public AdminController(IAdminService svc) => _svc = svc;

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] UserFilterDto filter)
            => Ok(await _svc.GetUsersAsync(filter));

        [HttpGet("users/{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var u = await _svc.GetUserByIdAsync(id);
            return u == null ? NotFound() : Ok(u);
        }

        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var u = await _svc.CreateUserAsync(dto);

            await _svc.LogActivityAsync(
                GetUserId(),
                "USER_CREATED",
                $"Utilisateur {u.Email} créé",
                "user-plus",
                entityType: "User",
                entityId: u.Id);

            return Ok(u);
        }

        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            var u = await _svc.UpdateUserAsync(id, dto);
            return u == null ? NotFound() : Ok(u);
        }

        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var ok = await _svc.DeleteUserAsync(id);

            if (ok)
            {
                await _svc.LogActivityAsync(
                    GetUserId(),
                    "USER_DELETED",
                    $"Utilisateur ID {id} supprimé",
                    "trash",
                    entityType: "User",
                    entityId: id);
            }

            return ok ? Ok(new { message = "Supprimé" }) : NotFound();
        }

        [HttpPatch("users/{id}/toggle-status")]
        public async Task<IActionResult> Toggle(int id)
        {
            var ok = await _svc.ToggleUserStatusAsync(id);
            return ok ? Ok(new { message = "Statut modifié" }) : NotFound();
        }

        [HttpPatch("users/{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id, [FromBody] ChangePasswordDto dto)
        {
            var ok = await _svc.ResetPasswordAsync(id, dto);
            return ok ? Ok(new { message = "Mot de passe réinitialisé" }) : NotFound();
        }

        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
            => Ok(await _svc.GetRolesAsync());

        [HttpPost("roles")]
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            return Ok(await _svc.CreateRoleAsync(dto));
        }

        [HttpDelete("roles/{id}")]
        public async Task<IActionResult> DeleteRole(int id)
        {
            var ok = await _svc.DeleteRoleAsync(id);
            return ok ? Ok() : NotFound();
        }

        [HttpGet("logs")]
        public async Task<IActionResult> GetLogs([FromQuery] ActivityLogFilterDto filter)
            => Ok(await _svc.GetLogsAsync(filter));

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}