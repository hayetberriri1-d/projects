namespace ElearningAPI.Interfaces
{
    public interface IAIGradingService
    {
        Task<(int score, string feedback)> GradeAnswerAsync(string question, string answer);
    }
}