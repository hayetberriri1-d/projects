// ================================================================
// FICHIER : Dtos/AdminDtos.cs
// ================================================================
using System.ComponentModel.DataAnnotations;
 
namespace ElearningAPI.Dtos
{
    public class UserListDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
 
    public class CreateUserDto
    {
        [Required] [StringLength(100, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;
        [Required] [EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required] [StringLength(100, MinimumLength = 8)]
        public string Password { get; set; } = string.Empty;
        [Required] public string Role { get; set; } = "Student";
    }
 
    public class UpdateUserDto
    {
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
    }
 
    public class ChangePasswordDto
    {
        [Required] [StringLength(100, MinimumLength = 8)]
        public string NewPassword { get; set; } = string.Empty;
    }
 
    public class UserFilterDto
    {
        public string? Search { get; set; }
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
 
    public class RoleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> Permissions { get; set; } = new();
        public int UserCount { get; set; }
    }
 
    public class CreateRoleDto
    {
        [Required] [StringLength(50)]
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> Permissions { get; set; } = new();
    }
 
    public class ActivityLogDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public string? EntityType { get; set; }
        public int? EntityId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
 
    public class ActivityLogFilterDto
    {
        public int? UserId { get; set; }
        public string? Action { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
 
    public class PagedResult<T>
    {
        public List<T> Data { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasNext => Page < TotalPages;
    }
 
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public T? Data { get; set; }
 
        public static ApiResponse<T> Ok(T data, string msg = "Success") =>
            new() { Success = true, Data = data, Message = msg };
        public static ApiResponse<T> Fail(string msg) =>
            new() { Success = false, Message = msg };
    }
}