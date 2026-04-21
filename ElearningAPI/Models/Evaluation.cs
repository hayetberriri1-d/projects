namespace ElearningAPI.Models
{
    public class Evaluation
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;

        public int? ModuleId { get; set; }

        public int DurationMinutes { get; set; }
        public int PassingScore { get; set; }
        public int MaxAttempts { get; set; } = 1;

        public bool ShuffleQuestions { get; set; }
        public bool ShowAnswersAfter { get; set; }

        public DateTime? AvailableFrom { get; set; }
        public DateTime? DueDate { get; set; }

        public bool IsPublished { get; set; }
        public bool IsDeleted { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public List<Question> Questions { get; set; } = new();
        public List<EvaluationResult> Results { get; set; } = new();
    }
}