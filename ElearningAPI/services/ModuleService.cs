using ElearningAPI.Data;
using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using ElearningAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ElearningAPI.Services
{
    public class ModuleService : IModuleService
    {
        private readonly AppDbContext _ctx;
        public ModuleService(AppDbContext ctx) => _ctx = ctx;

        public async Task<List<ModuleDto>> GetModulesAsync(int courseId, bool publishedOnly = false)
        {
            var q = _ctx.CourseModules
                .Include(m => m.Lessons.Where(l => !l.IsDeleted))
                .Where(m => m.CourseId == courseId && !m.IsDeleted);
            if (publishedOnly) q = q.Where(m => m.IsPublished);

            return await q.OrderBy(m => m.Order).Select(m => new ModuleDto
            {
                Id = m.Id, CourseId = m.CourseId, Title = m.Title, Description = m.Description,
                Order = m.Order, IsPublished = m.IsPublished,
                LessonCount = m.Lessons.Count(l => !l.IsDeleted),
                TotalDurationMinutes = m.Lessons.Where(l => !l.IsDeleted).Sum(l => l.DurationMinutes),
                Lessons = m.Lessons.Where(l => !l.IsDeleted).OrderBy(l => l.Order)
                    .Select(l => new LessonDto
                    {
                        Id = l.Id, ModuleId = l.ModuleId, Title = l.Title, Description = l.Description,
                        Type = l.Type, VideoUrl = l.VideoUrl, ArticleContent = l.ArticleContent,
                        DurationMinutes = l.DurationMinutes, Order = l.Order,
                        IsFree = l.IsFree, IsPublished = l.IsPublished, ResourceUrls = l.ResourceUrls
                    }).ToList()
            }).ToListAsync();
        }

        public async Task<ModuleDto> CreateModuleAsync(int courseId, CreateModuleDto dto)
        {
            var count = await _ctx.CourseModules.CountAsync(m => m.CourseId == courseId && !m.IsDeleted);
            var m = new CourseModule
            {
                CourseId = courseId, Title = dto.Title, Description = dto.Description,
                Order = dto.Order > 0 ? dto.Order : count + 1
            };
            _ctx.CourseModules.Add(m);
            await _ctx.SaveChangesAsync();
            return (await GetModulesAsync(courseId)).First(x => x.Id == m.Id);
        }

        public async Task<ModuleDto?> UpdateModuleAsync(int moduleId, UpdateModuleDto dto)
        {
            var m = await _ctx.CourseModules.FindAsync(moduleId);
            if (m == null || m.IsDeleted) return null;
            if (dto.Title != null) m.Title = dto.Title;
            if (dto.Description != null) m.Description = dto.Description;
            if (dto.Order.HasValue) m.Order = dto.Order.Value;
            if (dto.IsPublished.HasValue) m.IsPublished = dto.IsPublished.Value;
            m.UpdatedAt = DateTime.UtcNow;
            await _ctx.SaveChangesAsync();
            return (await GetModulesAsync(m.CourseId)).FirstOrDefault(x => x.Id == moduleId);
        }

        public async Task<bool> DeleteModuleAsync(int moduleId)
        {
            var m = await _ctx.CourseModules.FindAsync(moduleId);
            if (m == null) return false;
            m.IsDeleted = true; m.UpdatedAt = DateTime.UtcNow;
            await _ctx.SaveChangesAsync(); return true;
        }

        public async Task<LessonDto> AddLessonAsync(int moduleId, CreateLessonDto dto)
        {
            var count = await _ctx.Lessons.CountAsync(l => l.ModuleId == moduleId && !l.IsDeleted);
            var l = new Lesson
            {
                ModuleId = moduleId, Title = dto.Title, Description = dto.Description,
                Type = dto.Type, VideoUrl = dto.VideoUrl, ArticleContent = dto.ArticleContent,
                DurationMinutes = dto.DurationMinutes, Order = dto.Order > 0 ? dto.Order : count + 1,
                IsFree = dto.IsFree, ResourceUrls = dto.ResourceUrls
            };
            _ctx.Lessons.Add(l);
            await _ctx.SaveChangesAsync();
            return new LessonDto
            {
                Id = l.Id, ModuleId = l.ModuleId, Title = l.Title, Description = l.Description,
                Type = l.Type, VideoUrl = l.VideoUrl, ArticleContent = l.ArticleContent,
                DurationMinutes = l.DurationMinutes, Order = l.Order,
                IsFree = l.IsFree, IsPublished = l.IsPublished, ResourceUrls = l.ResourceUrls
            };
        }

        public async Task<LessonDto?> UpdateLessonAsync(int lessonId, UpdateLessonDto dto)
        {
            var l = await _ctx.Lessons.FindAsync(lessonId);
            if (l == null || l.IsDeleted) return null;
            if (dto.Title != null) l.Title = dto.Title;
            if (dto.Description != null) l.Description = dto.Description;
            if (dto.VideoUrl != null) l.VideoUrl = dto.VideoUrl;
            if (dto.ArticleContent != null) l.ArticleContent = dto.ArticleContent;
            if (dto.DurationMinutes.HasValue) l.DurationMinutes = dto.DurationMinutes.Value;
            if (dto.Order.HasValue) l.Order = dto.Order.Value;
            if (dto.IsFree.HasValue) l.IsFree = dto.IsFree.Value;
            if (dto.IsPublished.HasValue) l.IsPublished = dto.IsPublished.Value;
            if (dto.ResourceUrls != null) l.ResourceUrls = dto.ResourceUrls;
            l.UpdatedAt = DateTime.UtcNow;
            await _ctx.SaveChangesAsync();
            return new LessonDto
            {
                Id = l.Id, ModuleId = l.ModuleId, Title = l.Title, Description = l.Description,
                Type = l.Type, VideoUrl = l.VideoUrl, ArticleContent = l.ArticleContent,
                DurationMinutes = l.DurationMinutes, Order = l.Order,
                IsFree = l.IsFree, IsPublished = l.IsPublished, ResourceUrls = l.ResourceUrls
            };
        }

        public async Task<bool> DeleteLessonAsync(int lessonId)
        {
            var l = await _ctx.Lessons.FindAsync(lessonId);
            if (l == null) return false;
            l.IsDeleted = true; l.UpdatedAt = DateTime.UtcNow;
            await _ctx.SaveChangesAsync(); return true;
        }

        public async Task<bool> ReorderModulesAsync(int courseId, List<int> orderedIds)
        {
            var modules = await _ctx.CourseModules.Where(m => m.CourseId == courseId).ToListAsync();
            for (int i = 0; i < orderedIds.Count; i++)
            {
                var m = modules.FirstOrDefault(m => m.Id == orderedIds[i]);
                if (m != null) m.Order = i + 1;
            }
            await _ctx.SaveChangesAsync(); return true;
        }

        public async Task<bool> ReorderLessonsAsync(int moduleId, List<int> orderedIds)
        {
            var lessons = await _ctx.Lessons.Where(l => l.ModuleId == moduleId).ToListAsync();
            for (int i = 0; i < orderedIds.Count; i++)
            {
                var l = lessons.FirstOrDefault(l => l.Id == orderedIds[i]);
                if (l != null) l.Order = i + 1;
            }
            await _ctx.SaveChangesAsync(); return true;
        }
    }
}