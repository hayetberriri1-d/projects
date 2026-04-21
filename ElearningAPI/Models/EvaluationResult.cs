namespace ElearningAPI.Models
{
    public class EvaluationResult
    {
        public int Id { get; set; }

        public int EvaluationId { get; set; }
        public Evaluation Evaluation { get; set; } = null!;

        public int StudentId { get; set; }
        public Student Student { get; set; } = null!;

        public int AttemptNumber { get; set; }

        public DateTime StartedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }

        public int TotalPoints { get; set; }
        public int PointsEarned { get; set; }

        public double Score { get; set; }
        public bool IsPassed { get; set; }

        public int TimeSpentSeconds { get; set; }

        public string? TeacherFeedback { get; set; }
        public bool IsReviewed { get; set; }
        public DateTime? FeedbackAt { get; set; }

        public List<StudentAnswer> Answers { get; set; } = new();
    }
}