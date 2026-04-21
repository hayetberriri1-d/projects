using ElearningAPI.Dtos;

namespace ElearningAPI.Interfaces
{
    public interface IProgressService
    {
        Task<CourseProgressDto?> GetCourseProgressAsync(int studentId, int courseId);
        Task<List<CourseProgressDto>> GetAllProgressAsync(int studentId);
        Task<LessonProgressDto> UpdateLessonProgressAsync(int studentId, UpdateLessonProgressDto dto);
        Task<bool> MarkLessonCompleteAsync(int studentId, int lessonId);
    }
}