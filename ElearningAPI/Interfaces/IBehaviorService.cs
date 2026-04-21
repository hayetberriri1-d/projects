using ElearningAPI.Models;
using System.Security.Claims;

namespace ElearningAPI.Services
{
    public interface IBehaviorService
    {
        Task TrackAsync(
            ClaimsPrincipal user,
            BehaviorType behaviorType,
            int? courseId = null,
            int? lessonId = null,
            int? evaluationId = null,
            string? metadata = null);
    }
}