
using ElearningAPI.Models;
using System.ComponentModel.DataAnnotations;
 using ElearningAPI.Models;
 
namespace ElearningAPI.Dtos
{
    // ---- Liste / Détail ----
    public class EvaluationListDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int PassingScore { get; set; }
        public int MaxAttempts { get; set; }
        public int QuestionCount { get; set; }
        public int TotalPoints { get; set; }
        public DateTime? DueDate { get; set; }
        public bool IsPublished { get; set; }
        public int SubmissionCount { get; set; }
        public double? AverageScore { get; set; }
        public double? PassRate { get; set; }
    }
 
    public class EvaluationDetailDto : EvaluationListDto
    {
        public bool ShuffleQuestions { get; set; }
        public bool ShowAnswersAfter { get; set; }
        public DateTime? AvailableFrom { get; set; }
        public List<QuestionDto> Questions { get; set; } = new();
    }
 
    // ---- Création ----
    public class CreateEvaluationDto
    {
        [Required] [StringLength(200, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        [Required] public int CourseId { get; set; }
        public int? ModuleId { get; set; }
        [Range(5, 300)] public int DurationMinutes { get; set; } = 30;
        [Range(0, 100)] public int PassingScore { get; set; } = 60;
        [Range(1, 10)] public int MaxAttempts { get; set; } = 3;
        public bool ShuffleQuestions { get; set; } = false;
        public bool ShowAnswersAfter { get; set; } = true;
        public DateTime? AvailableFrom { get; set; }
        public DateTime? DueDate { get; set; }
        public List<CreateQuestionDto> Questions { get; set; } = new();
    }
 
    public class UpdateEvaluationDto
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int? DurationMinutes { get; set; }
        public int? PassingScore { get; set; }
        public int? MaxAttempts { get; set; }
        public bool? ShuffleQuestions { get; set; }
        public bool? ShowAnswersAfter { get; set; }
        public DateTime? AvailableFrom { get; set; }
        public DateTime? DueDate { get; set; }
        public bool? IsPublished { get; set; }
    }
 
    // ---- Questions ----
    public class QuestionDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public QuestionType Type { get; set; }
        public DifficultyLevel Difficulty { get; set; }
        public int Points { get; set; }
        public int Order { get; set; }
        public string? Explanation { get; set; }
        public string? MediaUrl { get; set; }
        public List<OptionDto> Options { get; set; } = new();
    }
 
    public class QuestionForStudentDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public QuestionType Type { get; set; }
        public DifficultyLevel Difficulty { get; set; }
        public int Points { get; set; }
        public int Order { get; set; }
        public string? MediaUrl { get; set; }
        public List<OptionForStudentDto> Options { get; set; } = new();
    }
 
    public class OptionDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
        public int Order { get; set; }
    }
 
    public class OptionForStudentDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public int Order { get; set; }
    }
 
    public class CreateQuestionDto
    {
        [Required] public string Text { get; set; } = string.Empty;
        public QuestionType Type { get; set; } = QuestionType.MultipleChoice;
        public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;
        [Range(1, 100)] public int Points { get; set; } = 1;
        public int Order { get; set; }
        public string? Explanation { get; set; }
        public string? MediaUrl { get; set; }
        public List<CreateOptionDto> Options { get; set; } = new();
    }
 
    public class CreateOptionDto
    {
        [Required] public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; } = false;
        public int Order { get; set; }
    }
 
    // ---- Soumission étudiant ----
    public class StartEvaluationResponseDto
    {
        public int ResultId { get; set; }
        public int EvaluationId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public DateTime StartedAt { get; set; }
        public int AttemptNumber { get; set; }
        public int AttemptsRemaining { get; set; }
        public List<QuestionForStudentDto> Questions { get; set; } = new();
    }
 
    public class SubmitEvaluationDto
    {
        [Required] public int ResultId { get; set; }
        [Required] public List<SubmitAnswerDto> Answers { get; set; } = new();
        public int TimeSpentSeconds { get; set; }
    }
 
    public class SubmitAnswerDto
    {
        public int QuestionId { get; set; }
        public string? TextAnswer { get; set; }
        public List<int> SelectedOptionIds { get; set; } = new();
    }
 
    // ---- Résultats ----
    public class EvaluationResultDto
    {
        public int Id { get; set; }
        public int EvaluationId { get; set; }
        public string EvaluationTitle { get; set; } = string.Empty;
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public double Score { get; set; }
        public int PointsEarned { get; set; }
        public int TotalPoints { get; set; }
        public bool IsPassed { get; set; }
        public int TimeSpentSeconds { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public string? TeacherFeedback { get; set; }
        public bool ShowAnswers { get; set; }
        public List<AnswerReviewDto> Answers { get; set; } = new();
    }
 
    public class AnswerReviewDto
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public QuestionType QuestionType { get; set; }
        public int MaxPoints { get; set; }
        public int PointsEarned { get; set; }
        public bool IsCorrect { get; set; }
        public string? TextAnswer { get; set; }
        public List<int> SelectedOptionIds { get; set; } = new();
        public List<int> CorrectOptionIds { get; set; } = new();
        public string? Explanation { get; set; }
        public string? TeacherComment { get; set; }
    }
 
    public class SubmitFeedbackDto
    {
        [Required] public string GeneralFeedback { get; set; } = string.Empty;
        public List<QuestionFeedbackItemDto> QuestionFeedbacks { get; set; } = new();
        public double? AdjustedScore { get; set; }
    }
 
    public class QuestionFeedbackItemDto
    {
        public int QuestionId { get; set; }
        public string Comment { get; set; } = string.Empty;
        public int? BonusPoints { get; set; }
    }
}