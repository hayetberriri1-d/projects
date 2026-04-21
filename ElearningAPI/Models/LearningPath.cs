namespace ElearningAPI.Models
{
    public class LearningPath
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public List<StudentLearningPath> StudentLearningPaths { get; set; } = new();
    }
}