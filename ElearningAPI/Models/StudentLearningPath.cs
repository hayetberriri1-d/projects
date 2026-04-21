namespace ElearningAPI.Models
{
    public class StudentLearningPath
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;

        public int LearningPathId { get; set; }
        public LearningPath LearningPath { get; set; } = null!;

        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public bool IsCompleted { get; set; }

        public DateTime? CompletedAt { get; set; }
    }
}