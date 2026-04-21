namespace ElearningAPI.Models
{
    public class Purchase
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int CourseId { get; set; }
        public decimal Amount { get; set; }

        public string Status { get; set; } = "Pending";
        public string PaymentMethod { get; set; }

        public string TransactionRef { get; set; } = Guid.NewGuid().ToString();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}