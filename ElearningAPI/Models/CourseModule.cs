namespace ElearningAPI.Models
{
    public class CourseModule
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Order { get; set; }
        public bool IsPublished { get; set; } = false;
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    }

    public class Lesson
    {
        public int Id { get; set; }
        public int ModuleId { get; set; }
        public CourseModule Module { get; set; } = null!;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Type { get; set; } = "Video";
        public string? VideoUrl { get; set; }
        public string? ArticleContent { get; set; }
        public int DurationMinutes { get; set; }
        public int Order { get; set; }
        public bool IsFree { get; set; } = false;
        public bool IsPublished { get; set; } = false;
        public bool IsDeleted { get; set; } = false;
        public string ResourceUrlsJson { get; set; } = "[]";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [System.ComponentModel.DataAnnotations.Schema.NotMapped]
        public List<string> ResourceUrls
        {
            get => System.Text.Json.JsonSerializer.Deserialize<List<string>>(ResourceUrlsJson) ?? new();
            set => ResourceUrlsJson = System.Text.Json.JsonSerializer.Serialize(value);
        }

        public ICollection<LessonProgress> Progresses { get; set; } = new List<LessonProgress>();
    }

    public class LessonProgress
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int LessonId { get; set; }
        public Lesson Lesson { get; set; } = null!;
        public bool IsCompleted { get; set; } = false;
        public int TimeSpentMinutes { get; set; } = 0;
        public double VideoProgressPercent { get; set; } = 0;
        public DateTime? CompletedAt { get; set; }
        public DateTime? LastAccessedAt { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}