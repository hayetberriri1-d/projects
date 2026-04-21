using ElearningAPI.Dtos;

namespace ElearningAPI.Interfaces
{
    public interface IModuleService
    {
        Task<List<ModuleDto>> GetModulesAsync(int courseId, bool publishedOnly = false);
        Task<ModuleDto> CreateModuleAsync(int courseId, CreateModuleDto dto);
        Task<ModuleDto?> UpdateModuleAsync(int moduleId, UpdateModuleDto dto);
        Task<bool> DeleteModuleAsync(int moduleId);
        Task<LessonDto> AddLessonAsync(int moduleId, CreateLessonDto dto);
        Task<LessonDto?> UpdateLessonAsync(int lessonId, UpdateLessonDto dto);
        Task<bool> DeleteLessonAsync(int lessonId);
        Task<bool> ReorderModulesAsync(int courseId, List<int> orderedIds);
        Task<bool> ReorderLessonsAsync(int moduleId, List<int> orderedIds);
    }
}