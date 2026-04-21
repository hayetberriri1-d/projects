using ElearningAPI.Data;
using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using ElearningAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ElearningAPI.Services
{
    public class AdminService : IAdminService
    {
        private readonly AppDbContext _ctx;

        public AdminService(AppDbContext ctx)
        {
            _ctx = ctx;
        }

        public async Task<PagedResult<UserListDto>> GetUsersAsync(UserFilterDto f)
        {
            var students = await _ctx.Students
                .Select(s => new UserListDto
                {
                    Id = s.Id,
                    FullName = s.Name,
                    Email = s.Email,
                    Role = "Student",
                    IsActive = s.Status == "active",
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();

            var teachers = await _ctx.Teachers
                .Select(t => new UserListDto
                {
                    Id = t.Id + 100000,
                    FullName = t.Name,
                    Email = t.Email,
                    Role = "Teacher",
                    IsActive = t.Status == "active",
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();

            var all = students.Concat(teachers).AsQueryable();

            if (!string.IsNullOrWhiteSpace(f.Search))
            {
                all = all.Where(u =>
                    u.FullName.Contains(f.Search) ||
                    u.Email.Contains(f.Search));
            }

            if (!string.IsNullOrWhiteSpace(f.Role))
            {
                all = all.Where(u => u.Role == f.Role);
            }

            if (f.IsActive.HasValue)
            {
                all = all.Where(u => u.IsActive == f.IsActive.Value);
            }

            var list = all.OrderByDescending(u => u.CreatedAt).ToList();
            int total = list.Count;

            var paged = list
                .Skip((f.Page - 1) * f.PageSize)
                .Take(f.PageSize)
                .ToList();

            return new PagedResult<UserListDto>
            {
                Data = paged,
                TotalCount = total,
                Page = f.Page,
                PageSize = f.PageSize
            };
        }

        public async Task<UserListDto?> GetUserByIdAsync(int id)
        {
            var s = await _ctx.Students.FindAsync(id);
            if (s != null)
            {
                return new UserListDto
                {
                    Id = s.Id,
                    FullName = s.Name,
                    Email = s.Email,
                    Role = "Student",
                    IsActive = s.Status == "active",
                    CreatedAt = s.CreatedAt
                };
            }

            var teacherRealId = id >= 100000 ? id - 100000 : id;
            var t = await _ctx.Teachers.FindAsync(teacherRealId);

            if (t != null)
            {
                return new UserListDto
                {
                    Id = t.Id + 100000,
                    FullName = t.Name,
                    Email = t.Email,
                    Role = "Teacher",
                    IsActive = t.Status == "active",
                    CreatedAt = t.CreatedAt
                };
            }

            return null;
        }

        public async Task<UserListDto> CreateUserAsync(CreateUserDto dto)
        {
            // FIX: Créer d'abord une entrée User avec mot de passe hashé
            // pour que le compte soit utilisable pour se connecter
            var hasher = new PasswordHasher<User>();
            var normalizedRole = dto.Role.ToLower(); // "student" ou "teacher"

            var user = new User
            {
                Name  = dto.FullName,
                Email = dto.Email.Trim().ToLower(),
                Role  = normalizedRole,
            };
            // Mot de passe par défaut si non fourni : "Azerty123!"
            var defaultPassword = string.IsNullOrWhiteSpace(dto.Password) ? "Azerty123!" : dto.Password;
            user.PasswordHash = hasher.HashPassword(user, defaultPassword);

            // Vérifier unicité email
            var exists = await _ctx.Users.AnyAsync(u => u.Email == user.Email);
            if (exists)
            {
                // Email déjà utilisé — récupérer l'utilisateur existant
                var existing = await _ctx.Users.FirstAsync(u => u.Email == user.Email);
                user = existing;
            }
            else
            {
                _ctx.Users.Add(user);
                await _ctx.SaveChangesAsync();
            }

            if (dto.Role == "Student" || normalizedRole == "student")
            {
                // Vérifier si Student lié existe déjà
                var existingStudent = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (existingStudent != null)
                {
                    return new UserListDto
                    {
                        Id = existingStudent.Id, FullName = existingStudent.Name,
                        Email = existingStudent.Email, Role = "Student",
                        IsActive = existingStudent.Status == "active", CreatedAt = existingStudent.CreatedAt
                    };
                }

                var s = new Student
                {
                    Name      = dto.FullName,
                    Email     = dto.Email,
                    Level     = "débutant",
                    Plan      = "free",
                    Progress  = 0,
                    Status    = "active",
                    UserId    = user.Id,        // FIX: lier au User
                    CreatedAt = DateTime.UtcNow
                };

                _ctx.Students.Add(s);
                await _ctx.SaveChangesAsync();

                return new UserListDto
                {
                    Id = s.Id, FullName = s.Name, Email = s.Email,
                    Role = "Student", IsActive = true, CreatedAt = s.CreatedAt
                };
            }
            else
            {
                // Vérifier si Teacher lié existe déjà
                var existingTeacher = await _ctx.Teachers.FirstOrDefaultAsync(t => t.UserId == user.Id);
                if (existingTeacher != null)
                {
                    return new UserListDto
                    {
                        Id = existingTeacher.Id + 100000, FullName = existingTeacher.Name,
                        Email = existingTeacher.Email, Role = "Teacher",
                        IsActive = existingTeacher.Status == "active", CreatedAt = existingTeacher.CreatedAt
                    };
                }

                var t = new Teacher
                {
                    Name       = dto.FullName,
                    Email      = dto.Email,
                    Subject    = "Non défini",
                    Status     = "active",
                    Experience = 0,
                    UserId     = user.Id,       // FIX: lier au User
                    CreatedAt  = DateTime.UtcNow
                };

                _ctx.Teachers.Add(t);
                await _ctx.SaveChangesAsync();

                return new UserListDto
                {
                    Id = t.Id + 100000, FullName = t.Name, Email = t.Email,
                    Role = "Teacher", IsActive = true, CreatedAt = t.CreatedAt
                };
            }
        }

        public async Task<UserListDto?> UpdateUserAsync(int id, UpdateUserDto dto)
        {
            var s = await _ctx.Students.FindAsync(id);
            if (s != null)
            {
                if (!string.IsNullOrWhiteSpace(dto.FullName))
                    s.Name = dto.FullName;

                if (!string.IsNullOrWhiteSpace(dto.Email))
                    s.Email = dto.Email;

                if (dto.IsActive.HasValue)
                    s.Status = dto.IsActive.Value ? "active" : "inactive";

                await _ctx.SaveChangesAsync();

                return new UserListDto
                {
                    Id = s.Id,
                    FullName = s.Name,
                    Email = s.Email,
                    Role = "Student",
                    IsActive = s.Status == "active",
                    CreatedAt = s.CreatedAt
                };
            }

            var teacherRealId = id >= 100000 ? id - 100000 : id;
            var t = await _ctx.Teachers.FindAsync(teacherRealId);

            if (t != null)
            {
                if (!string.IsNullOrWhiteSpace(dto.FullName))
                    t.Name = dto.FullName;

                if (!string.IsNullOrWhiteSpace(dto.Email))
                    t.Email = dto.Email;

                if (dto.IsActive.HasValue)
                    t.Status = dto.IsActive.Value ? "active" : "inactive";

                await _ctx.SaveChangesAsync();

                return new UserListDto
                {
                    Id = t.Id + 100000,
                    FullName = t.Name,
                    Email = t.Email,
                    Role = "Teacher",
                    IsActive = t.Status == "active",
                    CreatedAt = t.CreatedAt
                };
            }

            return null;
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            var s = await _ctx.Students.FindAsync(id);
            if (s != null)
            {
                s.Status = "deleted";
                await _ctx.SaveChangesAsync();
                return true;
            }

            var teacherRealId = id >= 100000 ? id - 100000 : id;
            var t = await _ctx.Teachers.FindAsync(teacherRealId);

            if (t != null)
            {
                t.Status = "deleted";
                await _ctx.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public async Task<bool> ToggleUserStatusAsync(int id)
        {
            var s = await _ctx.Students.FindAsync(id);
            if (s != null)
            {
                s.Status = s.Status == "active" ? "inactive" : "active";
                await _ctx.SaveChangesAsync();
                return true;
            }

            var teacherRealId = id >= 100000 ? id - 100000 : id;
            var t = await _ctx.Teachers.FindAsync(teacherRealId);

            if (t != null)
            {
                t.Status = t.Status == "active" ? "inactive" : "active";
                await _ctx.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public Task<bool> ResetPasswordAsync(int id, ChangePasswordDto dto)
        {
            // A remplacer par ton vrai système d'authentification / hash
            return Task.FromResult(true);
        }

        public async Task<List<RoleDto>> GetRolesAsync()
        {
            return await _ctx.AppRoles
                .Select(r => new RoleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    Permissions = string.IsNullOrWhiteSpace(r.Permissions)
                        ? new List<string>()
                        : r.Permissions.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
                })
                .ToListAsync();
        }

        public async Task<RoleDto> CreateRoleAsync(CreateRoleDto dto)
        {
            var role = new AppRole
            {
                Name = dto.Name,
                Description = dto.Description,
                Permissions = dto.Permissions == null || !dto.Permissions.Any()
                    ? string.Empty
                    : string.Join(",", dto.Permissions)
            };

            _ctx.AppRoles.Add(role);
            await _ctx.SaveChangesAsync();

            return new RoleDto
            {
                Id = role.Id,
                Name = role.Name,
                Description = role.Description,
                Permissions = string.IsNullOrWhiteSpace(role.Permissions)
                    ? new List<string>()
                    : role.Permissions.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
            };
        }

        public async Task<bool> DeleteRoleAsync(int id)
        {
            var r = await _ctx.AppRoles.FindAsync(id);
            if (r == null)
                return false;

            _ctx.AppRoles.Remove(r);
            await _ctx.SaveChangesAsync();
            return true;
        }

        public async Task<PagedResult<ActivityLogDto>> GetLogsAsync(ActivityLogFilterDto f)
        {
            var q = _ctx.ActivityLogs.AsQueryable();

            if (f.UserId.HasValue)
                q = q.Where(a => a.UserId == f.UserId.Value);

            if (!string.IsNullOrWhiteSpace(f.Action))
                q = q.Where(a => a.Action.Contains(f.Action));

            if (f.From.HasValue)
                q = q.Where(a => a.CreatedAt >= f.From.Value);

            if (f.To.HasValue)
                q = q.Where(a => a.CreatedAt <= f.To.Value);

            int total = await q.CountAsync();

            var items = await q
                .OrderByDescending(a => a.CreatedAt)
                .Skip((f.Page - 1) * f.PageSize)
                .Take(f.PageSize)
                .Select(a => new ActivityLogDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    Action = a.Action,
                    Details = a.Details,
                    Icon = a.Icon,
                    IpAddress = a.IpAddress,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();

            return new PagedResult<ActivityLogDto>
            {
                Data = items,
                TotalCount = total,
                Page = f.Page,
                PageSize = f.PageSize
            };
        }

        public async Task LogActivityAsync(
            int userId,
            string action,
            string details,
            string icon = "activity",
            int? courseId = null,
            string? entityType = null,
            int? entityId = null)
        {
            var log = new ActivityLog
            {
                UserId = userId,
                Action = action,
                Details = details,
                Icon = icon,
                CourseId = courseId,
                EntityType = entityType,
                EntityId = entityId,
                CreatedAt = DateTime.UtcNow
            };

            _ctx.ActivityLogs.Add(log);
            await _ctx.SaveChangesAsync();
        }
    }
}