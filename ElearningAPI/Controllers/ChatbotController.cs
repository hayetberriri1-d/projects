using ElearningAPI.Dtos;
using ElearningAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ElearningAPI.Controllers
{
    [ApiController]
    [Route("api/chatbot")]
    public class ChatbotController : ControllerBase
    {
        private readonly ChatbotService _chatbot;

        public ChatbotController(ChatbotService chatbot)
        {
            _chatbot = chatbot;
        }

        /// <summary>
        /// Endpoint principal du chatbot pédagogique.
        /// Accessible par tous les utilisateurs authentifiés et les visiteurs.
        /// </summary>
        [HttpPost("message")]
        [AllowAnonymous]
        public async Task<IActionResult> SendMessage([FromBody] ChatMessageDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Message))
                return BadRequest(new { error = "Le message ne peut pas être vide." });

            // Récupérer le rôle si authentifié
            var role = User.FindFirstValue(ClaimTypes.Role) ?? "visiteur";
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var response = await _chatbot.GetResponseAsync(dto.Message, dto.History ?? new List<ChatTurn>(), role);

            return Ok(new ChatResponseDto
            {
                Message = response,
                Timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// FAQ intelligente : questions fréquentes prédéfinies
        /// </summary>
        [HttpGet("faq")]
        [AllowAnonymous]
        public IActionResult GetFaq()
        {
            var faq = new[]
            {
                new { question = "Comment m'inscrire à un cours ?", category = "Inscription" },
                new { question = "Comment suivre ma progression ?", category = "Progression" },
                new { question = "Comment passer un quiz ?", category = "Évaluation" },
                new { question = "Comment obtenir des recommandations personnalisées ?", category = "IA" },
                new { question = "Comment contacter un enseignant ?", category = "Support" },
                new { question = "Comment réinitialiser mon mot de passe ?", category = "Compte" },
                new { question = "Les cours sont-ils gratuits ?", category = "Tarifs" },
                new { question = "Comment obtenir un certificat ?", category = "Certification" },
            };
            return Ok(faq);
        }
    }
}