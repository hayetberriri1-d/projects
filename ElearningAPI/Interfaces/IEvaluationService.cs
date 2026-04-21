using ElearningAPI.Dtos;

namespace ElearningAPI.Interfaces
{
    public interface IEvaluationService
    {
        Task<PagedResult<EvaluationListDto>> GetEvaluationsAsync(int? courseId, int page, int pageSize);

        Task<EvaluationDetailDto?> GetEvaluationByIdAsync(int id);

        Task<EvaluationDetailDto> CreateEvaluationAsync(CreateEvaluationDto dto, int teacherId);

        Task<EvaluationDetailDto> UpdateEvaluationAsync(int id, UpdateEvaluationDto dto);

        Task<bool> DeleteEvaluationAsync(int id);

        Task PublishEvaluationAsync(int id);

        Task StartEvaluationAsync(int evaluationId, int studentId);

        Task<EvaluationResultDto> SubmitEvaluationAsync(SubmitEvaluationDto dto, int studentId);

        Task<EvaluationResultDto?> GetResultByIdAsync(int id);

        Task<PagedResult<EvaluationResultDto>> GetEvaluationResultsAsync(int evaluationId, int page, int pageSize);

        Task SubmitFeedbackAsync(int resultId, SubmitFeedbackDto dto);

        Task<QuestionDto> AddQuestionAsync(int evaluationId, CreateQuestionDto dto);

        Task<bool> DeleteQuestionAsync(int questionId);

        Task ReorderQuestionsAsync(int evaluationId, List<int> questionIds);

        Task<PagedResult<EvaluationResultDto>> GetStudentResultsAsync(int studentId, int? evaluationId);
    }
}