namespace ElearningAPI.Models
{
    public class AppRole
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        // Permissions stockées en JSON ou string simple
        public string? Permissions { get; set; }
    }
}