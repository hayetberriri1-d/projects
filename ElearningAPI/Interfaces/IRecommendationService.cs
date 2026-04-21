using ElearningAPI.Dtos;

namespace ElearningAPI.Interfaces
{
    public interface IRecommendationService
    {
        Task<RecommendationResponseDto> GetRecommendationsAsync(int studentId, int count = 10);
        Task<List<RecommendedCourseDto>> GetTrendingCoursesAsync(int count = 10);
        Task<List<RecommendedCourseDto>> GetSimilarCoursesAsync(int courseId, int count = 5);
        Task<List<LearningPathDto>> GetLearningPathsAsync(int studentId);
        Task<StudentInterestProfileDto> GetStudentInterestProfileAsync(int studentId);
        Task TrackBehaviorAsync(int userId, TrackBehaviorDto dto);
    }
}