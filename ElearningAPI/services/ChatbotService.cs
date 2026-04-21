using ElearningAPI.Dtos;
using System.Net.Http.Json;
using System.Text.Json;

namespace ElearningAPI.Services
{
    /// <summary>
    /// Service de chatbot pédagogique intelligent.
    /// Utilise Groq API (GRATUIT) avec LLaMA 3.1 — compatible format OpenAI.
    /// Groq est ultra-rapide et ne coûte rien : console.groq.com
    /// </summary>
    public class ChatbotService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly ILogger<ChatbotService> _logger;

        // ── URL Groq (compatible format OpenAI) ──────────────────────────────
        private const string GroqApiUrl = "https://api.groq.com/openai/v1/chat/completions";

        // ── Modèle Groq gratuit et rapide ────────────────────────────────────
        // Options disponibles gratuitement :
        //   "llama-3.1-8b-instant"     → très rapide, léger
        //   "llama-3.3-70b-versatile"  → plus intelligent, un peu plus lent
        //   "gemma2-9b-it"             → Google Gemma 2, bon équilibre
        private const string GroqModel = "llama-3.1-8b-instant";

        // ── Réponses locales pour questions très fréquentes ──────────────────
        // Ces réponses sont retournées immédiatement SANS appel API (0 coût, 0 délai)
        private static readonly Dictionary<string, string> _faqResponses =
            new(StringComparer.OrdinalIgnoreCase)
        {
            ["bonjour"]      = "Bonjour ! Je suis votre assistant pédagogique virtuel 🎓. Comment puis-je vous aider aujourd'hui ?",
            ["salut"]        = "Salut ! Comment puis-je vous aider dans votre apprentissage aujourd'hui ?",
            ["aide"]         = "Je peux vous aider sur : l'inscription aux cours, la progression, les quiz, les recommandations IA, et bien plus. Posez-moi votre question !",
            ["certificat"]   = "Pour obtenir un certificat, complétez 100% des leçons du cours et réussissez l'évaluation finale. Votre certificat sera disponible dans votre tableau de bord.",
            ["mot de passe"] = "Pour réinitialiser votre mot de passe, cliquez sur 'Mot de passe oublié' sur la page de connexion. Un email vous sera envoyé.",
            ["merci"]        = "De rien ! N'hésitez pas si vous avez d'autres questions. Bon apprentissage ! 😊",
            ["prix"]         = "La majorité des cours sont gratuits sur EduBoard. Certains cours premium peuvent avoir un tarif. Consultez la page de chaque cours pour les détails.",
            ["contact"]      = "Pour contacter un enseignant, accédez à la page de son cours et utilisez la messagerie intégrée. Pour le support technique, contactez l'administrateur.",
        };

        // ── Système prompt spécialisé EduBoard ───────────────────────────────
        private const string SystemPrompt = @"
Tu es EduBot, l'assistant pédagogique virtuel intelligent de la plateforme EduBoard (e-learning).
Ton rôle est d'aider les apprenants, enseignants et visiteurs avec :

1. NAVIGATION & INSCRIPTION
   - Comment s'inscrire à un cours, naviguer dans la plateforme
   - Explication des fonctionnalités (tableau de bord, quiz, progression, recommandations IA)

2. SUPPORT PÉDAGOGIQUE
   - Expliquer des concepts de manière claire et pédagogique
   - Donner des indices SANS donner directement les réponses aux quiz
   - Encourager l'apprenant, suggérer des méthodes d'apprentissage efficaces

3. RECOMMANDATIONS ADAPTATIVES
   - Expliquer comment fonctionne le système de recommandation IA de la plateforme
   - Suggérer des stratégies d'apprentissage selon le niveau (débutant/intermédiaire/avancé)

4. FAQ & SUPPORT TECHNIQUE
   - Questions fréquentes : mot de passe, certificats, tarifs, contact enseignant
   - Problèmes techniques courants

RÈGLES IMPORTANTES :
- Réponds TOUJOURS en français, même si on te parle en anglais
- Sois encourageant, bienveillant et pédagogique dans tous tes messages
- Pour les questions de quiz/devoirs : donne des INDICES, jamais les réponses directes
- Sois concis : 3-5 phrases maximum sauf si une longue explication est vraiment nécessaire
- Si tu ne connais pas quelque chose de spécifique à EduBoard, dis-le honnêtement
- Utilise des emojis avec modération (1-2 par réponse maximum)
- Ne mentionne JAMAIS que tu es LLaMA ou que tu utilises Groq — tu es 'EduBot'
";

        public ChatbotService(HttpClient http, IConfiguration config, ILogger<ChatbotService> logger)
        {
            _http    = http;
            _config  = config;
            _logger  = logger;
        }

        public async Task<string> GetResponseAsync(
            string userMessage,
            List<ChatTurn> history,
            string userRole = "visiteur")
        {
            // ── Étape 1 : FAQ locale (instantané, sans API) ──────────────────
            var localAnswer = TryGetLocalAnswer(userMessage);
            if (localAnswer != null) return localAnswer;

            // ── Étape 2 : Appel Groq API (gratuit) ──────────────────────────
            var apiKey = _config["Groq:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey) || apiKey == "VOTRE_CLE_GROQ_ICI")
            {
                _logger.LogWarning("Groq API Key manquante dans appsettings.json. Mode fallback activé.");
                return GetFallbackResponse(userMessage);
            }

            try
            {
                // Préparer les headers pour Groq
                _http.DefaultRequestHeaders.Clear();
                _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                // Construire l'historique de conversation (max 8 échanges pour rester léger)
                var messages = new List<object>
                {
                    new
                    {
                        role    = "system",
                        content = SystemPrompt + $"\nRôle de l'utilisateur actuel : {userRole}"
                    }
                };

                // Ajouter l'historique des échanges précédents
                foreach (var turn in history.TakeLast(8))
                {
                    messages.Add(new { role = "user",      content = turn.User });
                    messages.Add(new { role = "assistant", content = turn.Assistant });
                }

                // Ajouter le message actuel
                messages.Add(new { role = "user", content = userMessage });

                // Payload compatible format OpenAI (Groq l'accepte tel quel)
                var payload = new
                {
                    model       = GroqModel,
                    messages,
                    max_tokens  = 600,
                    temperature = 0.7,
                    top_p       = 0.9
                };

                var response = await _http.PostAsJsonAsync(GroqApiUrl, payload);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Groq API erreur {Status}: {Body}", response.StatusCode, errorBody);
                    return GetFallbackResponse(userMessage);
                }

                // Parser la réponse (format identique à OpenAI)
                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);

                var content = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                return string.IsNullOrWhiteSpace(content)
                    ? GetFallbackResponse(userMessage)
                    : content.Trim();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur réseau lors de l'appel Groq");
                return GetFallbackResponse(userMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de l'appel Groq");
                return GetFallbackResponse(userMessage);
            }
        }

        // ── Recherche dans FAQ locale ────────────────────────────────────────
        private static string? TryGetLocalAnswer(string message)
        {
            var lower = message.ToLower().Trim();
            foreach (var (key, value) in _faqResponses)
                if (lower.Contains(key.ToLower()))
                    return value;
            return null;
        }

        // ── Réponses de fallback (si pas de clé API configurée) ─────────────
        private static string GetFallbackResponse(string message)
        {
            var lower = message.ToLower();

            if (lower.Contains("cours") || lower.Contains("apprendre") || lower.Contains("formation"))
                return "Pour accéder aux cours, rendez-vous dans la section 'Cours' du menu. Vous pouvez filtrer par catégorie et niveau. 📚";

            if (lower.Contains("quiz") || lower.Contains("évaluation") || lower.Contains("test") || lower.Contains("examen"))
                return "Les quiz sont disponibles dans chaque cours. Votre résultat est analysé par notre IA pour adapter votre parcours d'apprentissage ! 🎯";

            if (lower.Contains("progress") || lower.Contains("tableau de bord") || lower.Contains("dashboard"))
                return "Votre progression est visible dans le tableau de bord. Vous y trouverez vos cours en cours, quiz passés et recommandations personnalisées. 📊";

            if (lower.Contains("recomm") || lower.Contains("suggestion") || lower.Contains("ia") || lower.Contains("intelligence"))
                return "Notre système IA analyse votre profil et votre historique pour vous proposer des cours adaptés à votre niveau et vos intérêts ! 🤖";

            if (lower.Contains("inscri") || lower.Contains("compte") || lower.Contains("register") || lower.Contains("créer"))
                return "Pour créer un compte, cliquez sur 'S'inscrire' sur la page d'accueil. Remplissez vos informations et commencez à apprendre ! ✅";

            if (lower.Contains("python") || lower.Contains("javascript") || lower.Contains("react") || lower.Contains("programmation"))
                return "Excellente question sur la programmation ! Consultez nos cours disponibles dans la section 'Cours'. Notre IA vous recommandera le module adapté à votre niveau. 💻";

            return "Je suis EduBot, votre assistant pédagogique ! Posez-moi des questions sur les cours, votre progression, les quiz ou les recommandations IA. Je suis là pour vous aider ! 🎓";
        }
    }
}
