using ElearningAPI.Dtos;

namespace ElearningAPI.Interfaces
{
    public interface IAdminService
    {
        Task<PagedResult<UserListDto>> GetUsersAsync(UserFilterDto filter);
        Task<UserListDto?> GetUserByIdAsync(int id);
        Task<UserListDto> CreateUserAsync(CreateUserDto dto);
        Task<UserListDto?> UpdateUserAsync(int id, UpdateUserDto dto);
        Task<bool> DeleteUserAsync(int id);
        Task<bool> ToggleUserStatusAsync(int id);
        Task<bool> ResetPasswordAsync(int id, ChangePasswordDto dto);
        Task<List<RoleDto>> GetRolesAsync();
        Task<RoleDto> CreateRoleAsync(CreateRoleDto dto);
        Task<bool> DeleteRoleAsync(int id);
        Task<PagedResult<ActivityLogDto>> GetLogsAsync(ActivityLogFilterDto filter);
        Task LogActivityAsync(int userId, string action, string details, string icon = "activity",
            int? courseId = null, string? entityType = null, int? entityId = null);
    }
}