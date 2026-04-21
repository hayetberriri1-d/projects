namespace ElearningAPI.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }

        public string Icon { get; set; } = "activity";

        public string? IpAddress { get; set; }

        public int? CourseId { get; set; }

        public string? EntityType { get; set; }
        public int? EntityId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}