namespace ElearningAPI.Models
{
    public class Course
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;

        // FIX: int? pour compatibilité avec OnDelete(SetNull)
        public int? TeacherId { get; set; }
        public int StudentsCount { get; set; }
        public int LessonsCount { get; set; }
        public int Progress { get; set; }

        public string Status { get; set; } = "draft";

        public string CourseType { get; set; } = "free";

        public decimal Price { get; set; } = 0;

        // URL du PDF de support de cours
        public string? ImageUrl { get; set; }

        // NOUVEAU : URL de la miniature/photo du cours (image de couverture)
        public string? ThumbnailUrl { get; set; }
    }
}
