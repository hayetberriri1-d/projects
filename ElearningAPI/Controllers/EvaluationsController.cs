using ElearningAPI.Dtos;
using ElearningAPI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/evaluations")]
    [Authorize] // utilisateur connecté obligatoire
    public class EvaluationsController : ControllerBase
    {
        private readonly IEvaluationService _svc;
        private readonly IAdminService _admin;

        public EvaluationsController(IEvaluationService svc, IAdminService admin)
        {
            _svc = svc;
            _admin = admin;
        }

        // =============================
        // 📌 PUBLIC (connecté)
        // =============================

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? courseId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            return Ok(await _svc.GetEvaluationsAsync(courseId, page, pageSize));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetEvaluationByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        // =============================
        // 👨‍🏫 TEACHER / ADMIN
        // =============================

        [HttpPost]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Create([FromBody] CreateEvaluationDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _svc.CreateEvaluationAsync(dto, GetUserId());

            await _admin.LogActivityAsync(
                GetUserId(),
                "EVALUATION_CREATED",
                $"Évaluation '{result.Title}' créée",
                "clipboard",
                result.CourseId,
                "Evaluation",
                result.Id);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateEvaluationDto dto)
        {
            var result = await _svc.UpdateEvaluationAsync(id, dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var ok = await _svc.DeleteEvaluationAsync(id);
            return ok ? Ok(new { message = "Supprimée" }) : NotFound();
        }

        [HttpPatch("{id}/publish")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Publish(int id)
        {
            await _svc.PublishEvaluationAsync(id);
            return Ok(new { message = "Publiée" });
        }

        [HttpPost("{id}/questions")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> AddQuestion(int id, [FromBody] CreateQuestionDto dto)
        {
            var result = await _svc.AddQuestionAsync(id, dto);
            return Ok(result);
        }

        [HttpDelete("questions/{questionId}")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> DeleteQuestion(int questionId)
        {
            var ok = await _svc.DeleteQuestionAsync(questionId);
            return ok ? Ok() : NotFound();
        }

        [HttpPut("{id}/questions/reorder")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> ReorderQuestions(int id, [FromBody] List<int> orderedIds)
        {
            await _svc.ReorderQuestionsAsync(id, orderedIds);
            return Ok(new { message = "Réordonné" });
        }

        [HttpGet("{id}/results")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> GetResults(
            int id,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            return Ok(await _svc.GetEvaluationResultsAsync(id, page, pageSize));
        }

        [HttpPost("results/{resultId}/feedback")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Feedback(int resultId, [FromBody] SubmitFeedbackDto dto)
        {
            await _svc.SubmitFeedbackAsync(resultId, dto);
            return Ok(new { message = "Feedback enregistré" });
        }

        // =============================
        // 🎓 STUDENT
        // =============================

        [HttpPost("{id}/start")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Start(int id)
        {
            await _svc.StartEvaluationAsync(id, GetUserId());
            return Ok();
        }

        [HttpPost("submit")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit([FromBody] SubmitEvaluationDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _svc.SubmitEvaluationAsync(dto, GetUserId());
            return Ok(result);
        }

        [HttpGet("my-results")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> GetMyResults([FromQuery] int? evaluationId)
        {
            return Ok(await _svc.GetStudentResultsAsync(GetUserId(), evaluationId));
        }

        // =============================
        // 🔐 PROTECTION RESULT
        // =============================

        [HttpGet("results/{resultId}")]
        public async Task<IActionResult> GetResult(int resultId)
        {
            var r = await _svc.GetResultByIdAsync(resultId);
            if (r == null) return NotFound();

            // sécurité : seul admin, teacher ou propriétaire
            if (!User.IsInRole("Admin") &&
                !User.IsInRole("Teacher") &&
                r.StudentId != GetUserId())
                return Forbid();

            return Ok(r);
        }

        // =============================
        // 🔧 UTILS
        // =============================

        private int GetUserId()
        {
            return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
    }
}