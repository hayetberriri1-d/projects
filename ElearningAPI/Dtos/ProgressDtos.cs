// ================================================================
// FICHIER : Dtos/ProgressDtos.cs
// ================================================================
using System.ComponentModel.DataAnnotations;
 
namespace ElearningAPI.Dtos
{
    public class CourseProgressDto
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public double OverallProgressPercent { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public int TotalTimeSpentMinutes { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? LastAccessedAt { get; set; }
        public bool IsCompleted { get; set; }
        public List<ModuleProgressDto> Modules { get; set; } = new();
    }
 
    public class ModuleProgressDto
    {
        public int ModuleId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Order { get; set; }
        public double ProgressPercent { get; set; }
        public int CompletedLessons { get; set; }
        public int TotalLessons { get; set; }
        public List<LessonProgressDto> Lessons { get; set; } = new();
    }
 
    public class LessonProgressDto
    {
        public int LessonId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int Order { get; set; }
        public bool IsCompleted { get; set; }
        public double VideoProgressPercent { get; set; }
        public int TimeSpentMinutes { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? LastAccessedAt { get; set; }
    }
 
    public class UpdateLessonProgressDto
    {
        [Required] public int LessonId { get; set; }
        public bool? IsCompleted { get; set; }
        public double? VideoProgressPercent { get; set; }
        public int? TimeSpentMinutes { get; set; }
        public string? Notes { get; set; }
    }
 
    // ---- Modules & Leçons ----
    public class ModuleDto
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Order { get; set; }
        public bool IsPublished { get; set; }
        public int LessonCount { get; set; }
        public int TotalDurationMinutes { get; set; }
        public List<LessonDto> Lessons { get; set; } = new();
    }
 
    public class LessonDto
    {
        public int Id { get; set; }
        public int ModuleId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string? ArticleContent { get; set; }
        public int DurationMinutes { get; set; }
        public int Order { get; set; }
        public bool IsFree { get; set; }
        public bool IsPublished { get; set; }
        public List<string> ResourceUrls { get; set; } = new();
    }
 
    public class CreateModuleDto
    {
        [Required] [StringLength(200, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Order { get; set; }
    }
 
    public class UpdateModuleDto
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int? Order { get; set; }
        public bool? IsPublished { get; set; }
    }
 
    public class CreateLessonDto
    {
        [Required] [StringLength(200, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        [Required] public string Type { get; set; } = "Video";
        public string? VideoUrl { get; set; }
        public string? ArticleContent { get; set; }
        [Range(1, 600)] public int DurationMinutes { get; set; }
        public int Order { get; set; }
        public bool IsFree { get; set; } = false;
        public List<string> ResourceUrls { get; set; } = new();
    }
 
    public class UpdateLessonDto
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? VideoUrl { get; set; }
        public string? ArticleContent { get; set; }
        public int? DurationMinutes { get; set; }
        public int? Order { get; set; }
        public bool? IsFree { get; set; }
        public bool? IsPublished { get; set; }
        public List<string>? ResourceUrls { get; set; }
    }
}
 