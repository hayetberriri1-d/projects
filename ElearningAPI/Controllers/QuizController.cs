using ElearningAPI.Data;
using ElearningAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class QuizController : ControllerBase
    {
        private readonly AppDbContext _ctx;

        public QuizController(AppDbContext ctx) => _ctx = ctx;

        [HttpGet]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> GetAll([FromQuery] int? courseId)
        {
            var query = _ctx.Evaluations
                .Include(e => e.Questions)
                .Where(e => !e.IsDeleted);

            if (courseId.HasValue)
                query = query.Where(e => e.CourseId == courseId.Value);

            var list = await query.OrderByDescending(e => e.Id).ToListAsync();

            return Ok(list.Select(e => new QuizSummaryDto
            {
                Id = e.Id,
                CourseId = e.CourseId,
                Title = e.Title,
                Level = e.PassingScore >= 70 ? "Avancé" : e.PassingScore >= 50 ? "Intermédiaire" : "Basique",
                PassingScore = e.PassingScore,
                QuestionCount = e.Questions.Count(q => !q.IsDeleted),
                TotalPoints = e.Questions.Where(q => !q.IsDeleted).Sum(q => q.Points),
                Status = e.IsPublished ? "active" : "draft",
                Attempts = 0,
                SuccessRate = 0
            }));
        }

        [HttpGet("course/{courseId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByCourse(int courseId)
        {
            var evals = await _ctx.Evaluations
                .Include(e => e.Questions)
                .Where(e => e.CourseId == courseId && e.IsPublished && !e.IsDeleted)
                .ToListAsync();

            return Ok(evals.Select(e => new QuizSummaryDto
            {
                Id = e.Id,
                CourseId = e.CourseId,
                Title = e.Title,
                Level = e.PassingScore >= 70 ? "Avancé" : "Basique",
                PassingScore = e.PassingScore,
                QuestionCount = e.Questions.Count(q => !q.IsDeleted),
                TotalPoints = e.Questions.Where(q => !q.IsDeleted).Sum(q => q.Points),
                Status = "active"
            }));
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id)
        {
            var e = await _ctx.Evaluations
                .Include(x => x.Questions.Where(q => !q.IsDeleted))
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (e == null)
                return NotFound(new { message = "Quiz introuvable" });

            return Ok(new QuizDetailDto
            {
                Id = e.Id,
                CourseId = e.CourseId,
                Title = e.Title,
                Level = e.PassingScore >= 70 ? "Avancé" : "Basique",
                PassingScore = e.PassingScore,
                Questions = e.Questions.Select(q => new QuestionDto
                {
                    Id = q.Id,
                    Text = q.Text,
                    Options = q.Options.OrderBy(o => o.Order).ThenBy(o => o.Id).Select(o => o.Text).ToList(),
                    Points = q.Points
                }).ToList()
            });
        }

        [HttpPost]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> Create([FromBody] CreateQuizRequest req)
        {
            try
            {
                if (req == null)
                    return BadRequest(new { message = "Données invalides." });

                if (req.CourseId <= 0)
                    return BadRequest(new { message = "Vous devez sélectionner un cours valide." });

                if (string.IsNullOrWhiteSpace(req.Title))
                    return BadRequest(new { message = "Le titre du quiz est obligatoire." });

                if (req.Questions == null || !req.Questions.Any())
                    return BadRequest(new { message = "Un quiz doit contenir au moins une question." });

                var courseExists = await _ctx.Courses.AnyAsync(c => c.Id == req.CourseId);
                if (!courseExists)
                    return BadRequest(new { message = "Le cours sélectionné est introuvable." });

                foreach (var q in req.Questions)
                {
                    if (string.IsNullOrWhiteSpace(q.Text))
                        return BadRequest(new { message = "Chaque question doit avoir un texte." });

                    if (q.Options == null || q.Options.Count < 2)
                        return BadRequest(new { message = "Chaque question doit contenir au moins 2 options." });

                    if (q.Options.Any(o => string.IsNullOrWhiteSpace(o)))
                        return BadRequest(new { message = "Les options ne doivent pas être vides." });

                    if (q.CorrectIndex < 0 || q.CorrectIndex >= q.Options.Count)
                        return BadRequest(new { message = "La bonne réponse sélectionnée est invalide." });

                    if (q.Points <= 0)
                        return BadRequest(new { message = "Les points doivent être supérieurs à 0." });
                }

                var eval = new Evaluation
                {
                    Title = req.Title.Trim(),
                    CourseId = req.CourseId,
                    PassingScore = req.PassingScore <= 0 ? 50 : req.PassingScore,
                    IsPublished = true,
                    DurationMinutes = 30,
                    MaxAttempts = 3
                };

                int order = 1;
                foreach (var qr in req.Questions)
                {
                    var question = new Question
                    {
                        Text = qr.Text.Trim(),
                        Points = qr.Points,
                        Type = QuestionType.MultipleChoice,
                        Order = order++
                    };

                    int optOrder = 1;
                    for (int i = 0; i < qr.Options.Count; i++)
                    {
                        question.Options.Add(new QuestionOption
                        {
                            Text = qr.Options[i].Trim(),
                            IsCorrect = i == qr.CorrectIndex,
                            Order = optOrder++
                        });
                    }

                    eval.Questions.Add(question);
                }

                _ctx.Evaluations.Add(eval);
                await _ctx.SaveChangesAsync();

                return Ok(new
                {
                    eval.Id,
                    eval.Title,
                    eval.CourseId,
                    eval.PassingScore,
                    message = "Quiz créé avec succès"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Erreur lors de la création du quiz",
                    detail = ex.Message
                });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "teacher,admin")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateQuizRequest req)
        {
            var eval = await _ctx.Evaluations
                .Include(e => e.Questions)
                .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);

            if (eval == null)
                return NotFound(new { message = "Quiz introuvable" });

            if (!string.IsNullOrWhiteSpace(req.Title))
                eval.Title = req.Title.Trim();

            if (req.PassingScore.HasValue)
                eval.PassingScore = req.PassingScore.Value;

            eval.UpdatedAt = DateTime.UtcNow;

            if (req.Questions != null && req.Questions.Any())
            {
                foreach (var q in req.Questions)
                {
                    if (string.IsNullOrWhiteSpace(q.Text))
                        return BadRequest(new { message = "Chaque question doit avoir un texte." });

                    if (q.Options == null || q.Options.Count < 2)
                        return BadRequest(new { message = "Chaque question doit contenir au moins 2 options." });

                    if (q.Options.Any(o => string.IsNullOrWhiteSpace(o)))
                        return BadRequest(new { message = "Les options ne doivent pas être vides." });

                    if (q.CorrectIndex < 0 || q.CorrectIndex >= q.Options.Count)
                        return BadRequest(new { message = "La bonne réponse sélectionnée est invalide." });

                    if (q.Points <= 0)
                        return BadRequest(new { message = "Les points doivent être supérieurs à 0." });
                }

                _ctx.Questions.RemoveRange(eval.Questions);
                eval.Questions.Clear();

                int order = 1;
                foreach (var qr in req.Questions)
                {
                    var question = new Question
                    {
                        Text = qr.Text.Trim(),
                        Points = qr.Points,
                        Type = QuestionType.MultipleChoice,
                        Order = order++
                    };

                    int optOrder = 1;
                    for (int i = 0; i < qr.Options.Count; i++)
                    {
                        question.Options.Add(new QuestionOption
                        {
                            Text = qr.Options[i].Trim(),
                            IsCorrect = i == qr.CorrectIndex,
                            Order = optOrder++
                        });
                    }

                    eval.Questions.Add(question);
                }
            }

            await _ctx.SaveChangesAsync();
            return Ok(new { message = "Quiz mis à jour avec succès" });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "admin,teacher")]
        public async Task<IActionResult> Delete(int id)
        {
            var eval = await _ctx.Evaluations.FindAsync(id);
            if (eval == null)
                return NotFound(new { message = "Quiz introuvable" });

            eval.IsDeleted = true;
            await _ctx.SaveChangesAsync();

            return Ok(new { message = "Quiz supprimé avec succès" });
        }

        [HttpPost("{id}/submit")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> Submit(int id, [FromBody] SubmitQuizRequest req)
        {
            var eval = await _ctx.Evaluations
                .Include(e => e.Questions.Where(q => !q.IsDeleted))
                    .ThenInclude(q => q.Options)
                .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);

            if (eval == null)
                return NotFound(new { message = "Quiz introuvable" });

            int earnedPoints = 0;
            int totalPoints = eval.Questions.Sum(q => q.Points);
            var results = new List<QuestionResult>();

            foreach (var q in eval.Questions)
            {
                var options = q.Options.OrderBy(o => o.Order).ThenBy(o => o.Id).ToList();
                var answer = req.Answers.FirstOrDefault(a => a.QuestionId == q.Id);
                int selectedIdx = answer?.SelectedIndex ?? -1;
                int correctIdx = options.FindIndex(o => o.IsCorrect);
                bool isCorrect = selectedIdx == correctIdx && selectedIdx >= 0;

                if (isCorrect)
                    earnedPoints += q.Points;

                results.Add(new QuestionResult
                {
                    QuestionId = q.Id,
                    QuestionText = q.Text,
                    SelectedIndex = selectedIdx,
                    CorrectIndex = correctIdx,
                    IsCorrect = isCorrect,
                    Points = q.Points
                });
            }

            int score = totalPoints > 0 ? (int)Math.Round((double)earnedPoints / totalPoints * 100) : 0;
            bool passed = score >= eval.PassingScore;

            var userId = GetUserId();
            var student = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == userId);

            if (student != null)
            {
                var result = new EvaluationResult
                {
                    EvaluationId = eval.Id,
                    StudentId = student.Id,
                    Score = score,
                    IsPassed = passed,
                    PointsEarned = earnedPoints,
                    TotalPoints = totalPoints,
                    StartedAt = DateTime.UtcNow.AddMinutes(-5),
                    SubmittedAt = DateTime.UtcNow
                };

                _ctx.EvaluationResults.Add(result);
                await _ctx.SaveChangesAsync();
            }

            return Ok(new QuizResultDto
            {
                QuizTitle = eval.Title,
                Score = score,
                EarnedPoints = earnedPoints,
                TotalPoints = totalPoints,
                Passed = passed,
                PassingScore = eval.PassingScore,
                Feedback = GenerateFeedback(score),
                Adaptation = AdapterParcours(score),
                QuestionResults = results
            });
        }

        [HttpGet("history")]
        [Authorize(Roles = "student")]
        public async Task<IActionResult> GetMyHistory()
        {
            try
            {
                var userId = GetUserId();
                var student = await _ctx.Students.FirstOrDefaultAsync(s => s.UserId == userId);
                if (student == null)
                    return Ok(new List<object>());

                var results = await _ctx.EvaluationResults
                    .Where(r => r.StudentId == student.Id)
                    .OrderByDescending(r => r.SubmittedAt)
                    .ToListAsync();

                var evalIds = results.Select(r => r.EvaluationId).Distinct().ToList();
                var evals = await _ctx.Evaluations
                    .Where(e => evalIds.Contains(e.Id))
                    .ToDictionaryAsync(e => e.Id, e => e.Title);

                return Ok(results.Select(r => new AttemptSummaryDto
                {
                    AttemptId = r.Id,
                    QuizId = r.EvaluationId,
                    QuizTitle = evals.TryGetValue(r.EvaluationId, out var title) ? title : "Quiz supprimé",
                    Score = (int)r.Score,
                    Passed = r.IsPassed,
                    AttemptDate = r.SubmittedAt ?? r.StartedAt
                }));
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Erreur chargement historique", detail = ex.Message });
            }
        }

        private int GetUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private static AdaptationDto AdapterParcours(int score) =>
            score >= 80
                ? new AdaptationDto { NextLevel = "Avancé", Message = "Excellent ! Tu passes aux modules avancés.", Action = "ADVANCE", RiskFlag = false }
                : score >= 50
                    ? new AdaptationDto { NextLevel = "Intermédiaire", Message = "Bien. Continue avec ton niveau actuel.", Action = "CONTINUE", RiskFlag = false }
                    : new AdaptationDto { NextLevel = "Basique", Message = "Revois les modules basiques avant de continuer.", Action = "REVIEW", RiskFlag = score < 30 };

        private static string GenerateFeedback(int score) =>
            score >= 90 ? "Parfait ! Maîtrise excellente du sujet." :
            score >= 75 ? "Très bien ! Quelques points à consolider." :
            score >= 50 ? "Passable. Revoir les questions manquées." :
            score >= 30 ? "Insuffisant. Reprendre le cours est conseillé." :
            "Score très faible. Recommence le cours depuis le début.";
    }

    public class QuizSummaryDto
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string Title { get; set; } = "";
        public string Level { get; set; } = "";
        public int PassingScore { get; set; }
        public int QuestionCount { get; set; }
        public int TotalPoints { get; set; }
        public string Status { get; set; } = "active";
        public int Attempts { get; set; }
        public double SuccessRate { get; set; }
    }

    public class QuizDetailDto
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string Title { get; set; } = "";
        public string Level { get; set; } = "";
        public int PassingScore { get; set; }
        public List<QuestionDto> Questions { get; set; } = new();
    }

    public class QuestionDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = "";
        public List<string> Options { get; set; } = new();
        public int Points { get; set; }
    }

    public class QuizResultDto
    {
        public string QuizTitle { get; set; } = "";
        public int Score { get; set; }
        public int EarnedPoints { get; set; }
        public int TotalPoints { get; set; }
        public bool Passed { get; set; }
        public int PassingScore { get; set; }
        public string Feedback { get; set; } = "";
        public AdaptationDto Adaptation { get; set; } = new();
        public List<QuestionResult> QuestionResults { get; set; } = new();
    }

    public class QuestionResult
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; } = "";
        public int SelectedIndex { get; set; }
        public int CorrectIndex { get; set; }
        public bool IsCorrect { get; set; }
        public int Points { get; set; }
    }

    public class AdaptationDto
    {
        public string NextLevel { get; set; } = "";
        public string Message { get; set; } = "";
        public string Action { get; set; } = "";
        public bool RiskFlag { get; set; }
    }

    public class AttemptSummaryDto
    {
        public int AttemptId { get; set; }
        public int QuizId { get; set; }
        public string QuizTitle { get; set; } = "";
        public int Score { get; set; }
        public bool Passed { get; set; }
        public DateTime AttemptDate { get; set; }
    }

    public class CreateQuizRequest
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = "";
        public string Level { get; set; } = "Basique";
        public int PassingScore { get; set; } = 50;
        public List<QuestionRequest> Questions { get; set; } = new();
    }

    public class UpdateQuizRequest
    {
        public string? Title { get; set; }
        public string? Level { get; set; }
        public int? PassingScore { get; set; }
        public List<QuestionRequest>? Questions { get; set; }
    }

    public class QuestionRequest
    {
        public string Text { get; set; } = "";
        public List<string> Options { get; set; } = new();
        public int CorrectIndex { get; set; }
        public int Points { get; set; } = 25;
    }

    public class SubmitQuizRequest
    {
        public List<QuizAnswerItem> Answers { get; set; } = new();
    }

    public class QuizAnswerItem
    {
        public int QuestionId { get; set; }
        public int SelectedIndex { get; set; }
    }
}