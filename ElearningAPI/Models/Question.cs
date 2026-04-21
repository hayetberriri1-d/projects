namespace ElearningAPI.Models
{
    public class Question
    {
        public int Id { get; set; }

        public int EvaluationId { get; set; }
        public Evaluation Evaluation { get; set; } = null!;

        public string Text { get; set; } = string.Empty;

        public QuestionType Type { get; set; }
        public DifficultyLevel Difficulty { get; set; }

        public int Points { get; set; }

        public int Order { get; set; }

        public string? Explanation { get; set; }
        public string? MediaUrl { get; set; }

        public bool IsDeleted { get; set; }

        public List<QuestionOption> Options { get; set; } = new();
    }
}