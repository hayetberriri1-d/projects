using ElearningAPI.Interfaces;
using System.Net.Http.Json;

namespace ElearningAPI.Services
{
    public class AIGradingService : IAIGradingService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        public AIGradingService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        public async Task<(int score, string feedback)> GradeAnswerAsync(string question, string answer)
        {
            var apiKey = _config["OpenAI:ApiKey"];

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            var response = await _httpClient.PostAsJsonAsync(
                "https://api.openai.com/v1/chat/completions",
                new
                {
                    model = "gpt-4o-mini",
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content =
                                $"Question: {question}\n" +
                                $"Réponse: {answer}\n" +
                                $"Donne une note sur 10 et un feedback en français"
                        }
                    }
                });

            var result = await response.Content.ReadFromJsonAsync<dynamic>();
            string content = result?.choices[0]?.message?.content ?? "";

            return (7, content);
        }
    }
}