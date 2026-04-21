using ElearningAPI.Data;
using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using ElearningAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ElearningAPI.Services
{
    public class ProgressService : IProgressService
    {
        private readonly AppDbContext _ctx;
        public ProgressService(AppDbContext ctx) => _ctx = ctx;

        public async Task<List<CourseProgressDto>> GetAllProgressAsync(int studentId)
        {
            var courseIds = await _ctx.Enrollments
                .Where(e => e.StudentId == studentId).Select(e => e.CourseId).ToListAsync();
            var result = new List<CourseProgressDto>();
            foreach (var id in courseIds)
            {
                var p = await GetCourseProgressAsync(studentId, id);
                if (p != null) result.Add(p);
            }
            return result;
        }

        public async Task<CourseProgressDto?> GetCourseProgressAsync(int studentId, int courseId)
        {
            var enrollment = await _ctx.Enrollments.Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (enrollment == null) return null;

            var modules = await _ctx.CourseModules.Include(m => m.Lessons.Where(l => !l.IsDeleted))
                .Where(m => m.CourseId == courseId && !m.IsDeleted)
                .OrderBy(m => m.Order).ToListAsync();

            var lessonIds = modules.SelectMany(m => m.Lessons).Select(l => l.Id).ToList();
            var progresses = await _ctx.LessonProgresses
                .Where(lp => lp.StudentId == studentId && lessonIds.Contains(lp.LessonId))
                .ToListAsync();

            var moduleDtos = modules.Select(m =>
            {
                var lessons = m.Lessons.OrderBy(l => l.Order).ToList();
                var lessonDtos = lessons.Select(l =>
                {
                    var lp = progresses.FirstOrDefault(p => p.LessonId == l.Id);
                    return new LessonProgressDto
                    {
                        LessonId = l.Id, Title = l.Title, Type = l.Type,
                        DurationMinutes = l.DurationMinutes, Order = l.Order,
                        IsCompleted = lp?.IsCompleted ?? false,
                        VideoProgressPercent = lp?.VideoProgressPercent ?? 0,
                        TimeSpentMinutes = lp?.TimeSpentMinutes ?? 0,
                        CompletedAt = lp?.CompletedAt, LastAccessedAt = lp?.LastAccessedAt
                    };
                }).ToList();

                int completed = lessonDtos.Count(l => l.IsCompleted);
                double pct = lessons.Count > 0 ? (completed * 100.0 / lessons.Count) : 0;

                return new ModuleProgressDto
                {
                    ModuleId = m.Id, Title = m.Title, Order = m.Order,
                    CompletedLessons = completed, TotalLessons = lessons.Count,
                    ProgressPercent = Math.Round(pct, 2), Lessons = lessonDtos
                };
            }).ToList();

            int totalLessons = moduleDtos.Sum(m => m.TotalLessons);
            int totalCompleted = moduleDtos.Sum(m => m.CompletedLessons);
            double overall = totalLessons > 0 ? (totalCompleted * 100.0 / totalLessons) : 0;

            return new CourseProgressDto
            {
                CourseId = courseId, CourseTitle = enrollment.Course.Title,
                OverallProgressPercent = Math.Round(overall, 2),
                CompletedLessons = totalCompleted, TotalLessons = totalLessons,
                TotalTimeSpentMinutes = progresses.Sum(p => p.TimeSpentMinutes),
                StartedAt = enrollment.EnrolledAt, CompletedAt = enrollment.CompletedAt,
                LastAccessedAt = enrollment.LastAccessedAt,
                IsCompleted = enrollment.ProgressPercent >= 100, Modules = moduleDtos
            };
        }

        public async Task<LessonProgressDto> UpdateLessonProgressAsync(int studentId, UpdateLessonProgressDto dto)
        {
            var lp = await _ctx.LessonProgresses
                .FirstOrDefaultAsync(p => p.StudentId == studentId && p.LessonId == dto.LessonId);
            if (lp == null)
            {
                lp = new LessonProgress { StudentId = studentId, LessonId = dto.LessonId };
                _ctx.LessonProgresses.Add(lp);
            }

            if (dto.VideoProgressPercent.HasValue)
                lp.VideoProgressPercent = Math.Min(dto.VideoProgressPercent.Value, 100);
            if (dto.TimeSpentMinutes.HasValue) lp.TimeSpentMinutes += dto.TimeSpentMinutes.Value;
            if (dto.IsCompleted == true && !lp.IsCompleted)
            {
                lp.IsCompleted = true; lp.CompletedAt = DateTime.UtcNow;
            }
            if (dto.Notes != null) lp.Notes = dto.Notes;
            lp.LastAccessedAt = DateTime.UtcNow; lp.UpdatedAt = DateTime.UtcNow;
            await _ctx.SaveChangesAsync();

            var lesson = await _ctx.Lessons.Include(l => l.Module)
                .FirstOrDefaultAsync(l => l.Id == dto.LessonId);
            if (lesson != null) await RecalcAsync(studentId, lesson.Module.CourseId);

            var lessonData = await _ctx.Lessons.FindAsync(dto.LessonId);
            return new LessonProgressDto
            {
                LessonId = lp.LessonId, Title = lessonData?.Title ?? "",
                Type = lessonData?.Type ?? "", DurationMinutes = lessonData?.DurationMinutes ?? 0,
                Order = lessonData?.Order ?? 0, IsCompleted = lp.IsCompleted,
                VideoProgressPercent = lp.VideoProgressPercent,
                TimeSpentMinutes = lp.TimeSpentMinutes,
                CompletedAt = lp.CompletedAt, LastAccessedAt = lp.LastAccessedAt
            };
        }

        public async Task<bool> MarkLessonCompleteAsync(int studentId, int lessonId)
        {
            await UpdateLessonProgressAsync(studentId, new UpdateLessonProgressDto
                { LessonId = lessonId, IsCompleted = true, VideoProgressPercent = 100 });
            return true;
        }

        private async Task RecalcAsync(int studentId, int courseId)
        {
            var enrollment = await _ctx.Enrollments
                .FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (enrollment == null) return;

            var lessonIds = await _ctx.Lessons.Include(l => l.Module)
                .Where(l => l.Module.CourseId == courseId && l.IsPublished && !l.IsDeleted)
                .Select(l => l.Id).ToListAsync();

            int total = lessonIds.Count;
            int done = await _ctx.LessonProgresses
                .CountAsync(lp => lp.StudentId == studentId
                    && lessonIds.Contains(lp.LessonId) && lp.IsCompleted);

            enrollment.ProgressPercent = total > 0 ? Math.Round(done * 100.0 / total, 2) : 0;
            enrollment.CompletedLessonsCount = done;
            enrollment.LastAccessedAt = DateTime.UtcNow;
            if (enrollment.ProgressPercent >= 100 && enrollment.CompletedAt == null)
                enrollment.CompletedAt = DateTime.UtcNow;
            await _ctx.SaveChangesAsync();
        }
    }
}