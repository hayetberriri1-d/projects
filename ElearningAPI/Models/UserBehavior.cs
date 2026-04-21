namespace ElearningAPI.Models
{
    public class UserBehavior
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;

        public BehaviorType BehaviorType { get; set; }

        public int? CourseId { get; set; }
        public int? LessonId { get; set; }
        public int? EvaluationId { get; set; }

        public string? Metadata { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}