using ElearningAPI.Models;
 
namespace ElearningAPI.Dtos


{
    public class RecommendedCourseDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public string TeacherName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Difficulty { get; set; } = string.Empty;
        public double Rating { get; set; }
        public int EnrollmentCount { get; set; }
        public int DurationHours { get; set; }
        public double RecommendationScore { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Strategy { get; set; } = string.Empty;
    }
 
    public class RecommendationResponseDto
    {
        public List<RecommendedCourseDto> ForYou { get; set; } = new();
        public List<RecommendedCourseDto> Trending { get; set; } = new();
        public List<RecommendedCourseDto> SimilarToEnrolled { get; set; } = new();
        public List<LearningPathDto> SuggestedPaths { get; set; } = new();
    }
 
    public class LearningPathDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Difficulty { get; set; } = string.Empty;
        public int EstimatedHours { get; set; }
        public int CourseCount { get; set; }
        public double? ProgressPercent { get; set; }
        public List<string> Tags { get; set; } = new();
        public List<RecommendedCourseDto> Courses { get; set; } = new();
    }
 
    public class TrackBehaviorDto
    {
        public BehaviorType Type { get; set; }
        public int? CourseId { get; set; }
        public int? LessonId { get; set; }
        public int? CategoryId { get; set; }
        public string? SearchQuery { get; set; }
        public int? DurationSeconds { get; set; }
    }
 
    public class StudentInterestProfileDto
    {
        public List<string> TopCategories { get; set; } = new();
        public string PreferredDifficulty { get; set; } = string.Empty;
        public double AverageSessionMinutes { get; set; }
        public string LearningStyle { get; set; } = string.Empty;
        public List<string> CompletedTopics { get; set; } = new();
        public List<string> WeakAreas { get; set; } = new();
    }
    public class ChatTurn
    {
        public string User { get; set; } = string.Empty;
        public string Assistant { get; set; } = string.Empty;
    }

    public class ChatMessageDto
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatTurn>? History { get; set; }
    }

    public class ChatResponseDto
    {
        public string Message { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
 