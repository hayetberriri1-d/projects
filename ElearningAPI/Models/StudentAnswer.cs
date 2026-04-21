namespace ElearningAPI.Models
{
    public class StudentAnswer
    {
        public int Id { get; set; }

        public int QuestionId { get; set; }
        public Question Question { get; set; } = null!;

        public string? TextAnswer { get; set; }

        // Stocké en JSON (ex: "[1,2]")
        public List<int>? SelectedOptionIds { get; set; }

        public bool IsCorrect { get; set; }

        public int PointsEarned { get; set; }

        public string? TeacherComment { get; set; }
    }
}