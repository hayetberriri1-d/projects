using ElearningAPI.Data;
using ElearningAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ElearningAPI.Services
{
    public class BehaviorService : IBehaviorService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<BehaviorService> _logger;

        public BehaviorService(AppDbContext context, ILogger<BehaviorService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task TrackAsync(
            ClaimsPrincipal user,
            BehaviorType behaviorType,
            int? courseId = null,
            int? lessonId = null,
            int? evaluationId = null,
            string? metadata = null)
        {
            try
            {
                if (user == null)
                {
                    _logger.LogWarning("TrackAsync arrêté : user null");
                    return;
                }

                if (user.Identity == null || !user.Identity.IsAuthenticated)
                {
                    _logger.LogWarning("TrackAsync arrêté : utilisateur non authentifié");
                    return;
                }

                var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                _logger.LogInformation("TrackAsync - NameIdentifier = {UserIdClaim}", userIdClaim);

                if (string.IsNullOrWhiteSpace(userIdClaim))
                {
                    _logger.LogWarning("TrackAsync arrêté : Claim NameIdentifier vide");
                    return;
                }

                if (!int.TryParse(userIdClaim, out int userId))
                {
                    _logger.LogWarning("TrackAsync arrêté : Claim NameIdentifier invalide = {UserIdClaim}", userIdClaim);
                    return;
                }

                var student = await _context.Students
                    .FirstOrDefaultAsync(s => s.UserId == userId);

                if (student == null)
                {
                    _logger.LogWarning("TrackAsync arrêté : aucun Student trouvé pour UserId = {UserId}", userId);
                    return;
                }

                var behavior = new UserBehavior
{
    StudentId = student.Id,
    BehaviorType = behaviorType,
    CourseId = courseId,
    LessonId = lessonId,
    EvaluationId = evaluationId,
    Metadata = metadata,
    CreatedAt = DateTime.UtcNow
};

                _context.UserBehaviors.Add(behavior);

                var rows = await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Behavior enregistré : StudentId={StudentId}, BehaviorType={BehaviorType}, Rows={Rows}",
                    student.Id,
                    behaviorType,
                    rows
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur TrackAsync");
                throw;
            }
        }
    }
}