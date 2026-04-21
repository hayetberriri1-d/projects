using ElearningAPI.Data;
using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using ElearningAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace ElearningAPI.Services
{
    public class EvaluationService : IEvaluationService
    {
        private readonly AppDbContext _ctx;
        private readonly IAIGradingService _ai;

        public EvaluationService(AppDbContext ctx, IAIGradingService ai)
        {
            _ctx = ctx;
            _ai = ai;
        }

        // ================= LIST =================
        public async Task<PagedResult<EvaluationListDto>> GetEvaluationsAsync(int? courseId, int page, int pageSize)
        {
            var q = _ctx.Evaluations
                .Include(e => e.Course)
                .Include(e => e.Questions)
                .Include(e => e.Results)
                .Where(e => !e.IsDeleted);

            if (courseId.HasValue)
                q = q.Where(e => e.CourseId == courseId.Value);

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(e => e.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<EvaluationListDto>
            {
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
                Data = items.Select(e => new EvaluationListDto
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,
                    CourseId = e.CourseId,
                    CourseName = e.Course.Title,
                    DurationMinutes = e.DurationMinutes,
                    PassingScore = e.PassingScore,
                    MaxAttempts = e.MaxAttempts,
                    QuestionCount = e.Questions.Count,
                    TotalPoints = e.Questions.Sum(x => x.Points),
                    SubmissionCount = e.Results.Count
                }).ToList()
            };
        }

        // ================= GET BY ID =================
        public async Task<EvaluationDetailDto?> GetEvaluationByIdAsync(int id)
        {
            var e = await _ctx.Evaluations
                .Include(x => x.Course)
                .Include(x => x.Questions)
                .Include(x => x.Results)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (e == null) return null;

            return new EvaluationDetailDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                CourseId = e.CourseId,
                CourseName = e.Course.Title,
                DurationMinutes = e.DurationMinutes,
                PassingScore = e.PassingScore,
                MaxAttempts = e.MaxAttempts,
                QuestionCount = e.Questions.Count,
                SubmissionCount = e.Results.Count,
                TotalPoints = e.Questions.Sum(x => x.Points)
            };
        }

        // ================= CREATE =================
        public async Task<EvaluationDetailDto> CreateEvaluationAsync(CreateEvaluationDto dto, int teacherId)
        {
            var eval = new Evaluation
            {
                Title = dto.Title,
                Description = dto.Description,
                CourseId = dto.CourseId,
                DurationMinutes = dto.DurationMinutes,
                PassingScore = dto.PassingScore,
                CreatedAt = DateTime.UtcNow
            };

            _ctx.Evaluations.Add(eval);
            await _ctx.SaveChangesAsync();

            return (await GetEvaluationByIdAsync(eval.Id))!;
        }

        // ================= UPDATE =================
        public async Task<EvaluationDetailDto> UpdateEvaluationAsync(int id, UpdateEvaluationDto dto)
        {
            var eval = await _ctx.Evaluations.FindAsync(id)
                ?? throw new Exception("Evaluation not found");

            if (dto.Title != null) eval.Title = dto.Title;
            if (dto.Description != null) eval.Description = dto.Description;
            if (dto.DurationMinutes.HasValue) eval.DurationMinutes = dto.DurationMinutes.Value;
            if (dto.PassingScore.HasValue) eval.PassingScore = dto.PassingScore.Value;

            await _ctx.SaveChangesAsync();

            return (await GetEvaluationByIdAsync(id))!;
        }

        // ================= DELETE =================
        public async Task<bool> DeleteEvaluationAsync(int id)
        {
            var eval = await _ctx.Evaluations.FindAsync(id);
            if (eval == null) return false;

            eval.IsDeleted = true;
            await _ctx.SaveChangesAsync();
            return true;
        }

        // ================= PUBLISH =================
        public async Task PublishEvaluationAsync(int id)
        {
            var eval = await _ctx.Evaluations.FindAsync(id)
                ?? throw new Exception("Evaluation not found");

            eval.IsPublished = true;
            await _ctx.SaveChangesAsync();
        }

        // ================= START =================
        public async Task StartEvaluationAsync(int evaluationId, int studentId)
        {
            var attempt = await _ctx.EvaluationResults
                .CountAsync(r => r.EvaluationId == evaluationId && r.StudentId == studentId);

            var result = new EvaluationResult
            {
                EvaluationId = evaluationId,
                StudentId = studentId,
                AttemptNumber = attempt + 1,
                StartedAt = DateTime.UtcNow
            };

            _ctx.EvaluationResults.Add(result);
            await _ctx.SaveChangesAsync();
        }

        // ================= SUBMIT =================
        public async Task<EvaluationResultDto> SubmitEvaluationAsync(SubmitEvaluationDto dto, int studentId)
        {
            var result = await _ctx.EvaluationResults
                .Include(r => r.Evaluation)
                    .ThenInclude(e => e.Questions)
                        .ThenInclude(q => q.Options)
                .Include(r => r.Answers)
                .FirstOrDefaultAsync(r => r.Id == dto.ResultId)
                ?? throw new Exception("Result not found");

            int earned = 0;
            int total = result.Evaluation.Questions.Sum(q => q.Points);

            foreach (var ans in dto.Answers)
            {
                var q = result.Evaluation.Questions.FirstOrDefault(x => x.Id == ans.QuestionId);
                if (q == null) continue;

                if (q.Type == QuestionType.OpenEnded)
                {
                    var ai = await _ai.GradeAnswerAsync(q.Text, ans.TextAnswer ?? "");

                    earned += ai.score;

                    result.Answers.Add(new StudentAnswer
                    {
                        QuestionId = q.Id,
                        TextAnswer = ans.TextAnswer,
                        IsCorrect = ai.score >= 5,
                        PointsEarned = ai.score,
                        TeacherComment = ai.feedback
                    });
                }
                else
                {
                    if (ans.SelectedOptionIds != null &&
                        q.Options.Any(o => ans.SelectedOptionIds.Contains(o.Id) && o.IsCorrect))
                    {
                        earned += q.Points;
                    }
                }
            }

            result.PointsEarned = earned;
            result.TotalPoints = total;
            result.Score = total == 0 ? 0 : (double)earned / total * 100;
            result.IsPassed = result.Score >= 50;
            result.SubmittedAt = DateTime.UtcNow;

            await _ctx.SaveChangesAsync();

            return new EvaluationResultDto
            {
                Id = result.Id,
                Score = result.Score,
                PointsEarned = result.PointsEarned
            };
        }

        // ================= RESULT =================
        public async Task<EvaluationResultDto?> GetResultByIdAsync(int id)
        {
            var r = await _ctx.EvaluationResults.FindAsync(id);
            if (r == null) return null;

            return new EvaluationResultDto
            {
                Id = r.Id,
                Score = r.Score,
                PointsEarned = r.PointsEarned
            };
        }

        // ================= RESULTS =================
        public async Task<PagedResult<EvaluationResultDto>> GetEvaluationResultsAsync(int evaluationId, int page, int pageSize)
        {
            var q = _ctx.EvaluationResults.Where(r => r.EvaluationId == evaluationId);

            var total = await q.CountAsync();

            var items = await q
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<EvaluationResultDto>
            {
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
                Data = items.Select(r => new EvaluationResultDto
                {
                    Id = r.Id,
                    Score = r.Score,
                    PointsEarned = r.PointsEarned
                }).ToList()
            };
        }

        // ================= FEEDBACK =================
        public async Task SubmitFeedbackAsync(int resultId, SubmitFeedbackDto dto)
        {
            var r = await _ctx.EvaluationResults.FindAsync(resultId)
                ?? throw new Exception("Result not found");

            r.TeacherFeedback = dto.GeneralFeedback;
            r.IsReviewed = true;
            r.FeedbackAt = DateTime.UtcNow;

            await _ctx.SaveChangesAsync();
        }

        // ================= QUESTIONS =================
        public async Task<QuestionDto> AddQuestionAsync(int evaluationId, CreateQuestionDto dto)
        {
            var q = new Question
            {
                EvaluationId = evaluationId,
                Text = dto.Text,
                Type = dto.Type,
                Points = dto.Points
            };

            _ctx.Questions.Add(q);
            await _ctx.SaveChangesAsync();

            return new QuestionDto
            {
                Id = q.Id,
                Text = q.Text,
                Type = q.Type,
                Points = q.Points
            };
        }

        public async Task<bool> DeleteQuestionAsync(int questionId)
        {
            var q = await _ctx.Questions.FindAsync(questionId);
            if (q == null) return false;

            _ctx.Questions.Remove(q);
            await _ctx.SaveChangesAsync();
            return true;
        }

        public async Task ReorderQuestionsAsync(int evaluationId, List<int> questionIds)
        {
            var questions = await _ctx.Questions
                .Where(x => x.EvaluationId == evaluationId)
                .ToListAsync();

            for (int i = 0; i < questionIds.Count; i++)
            {
                var q = questions.FirstOrDefault(x => x.Id == questionIds[i]);
                if (q != null)
                    q.Order = i;
            }

            await _ctx.SaveChangesAsync();
        }

        // ================= STUDENT RESULTS =================
        public async Task<PagedResult<EvaluationResultDto>> GetStudentResultsAsync(int studentId, int? evaluationId)
        {
            var q = _ctx.EvaluationResults.Where(r => r.StudentId == studentId);

            if (evaluationId.HasValue)
                q = q.Where(r => r.EvaluationId == evaluationId.Value);

            var total = await q.CountAsync();

            var items = await q.ToListAsync();

            return new PagedResult<EvaluationResultDto>
            {
                TotalCount = total,
                Page = 1,
                PageSize = total == 0 ? 1 : total,
                Data = items.Select(r => new EvaluationResultDto
                {
                    Id = r.Id,
                    Score = r.Score,
                    PointsEarned = r.PointsEarned
                }).ToList()
            };
        }
    }
}