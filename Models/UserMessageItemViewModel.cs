namespace MYAcademy_IdentityEmailProject.Models
{
    public class UserMessageItemViewModel
    {
        public int MessageId { get; set; }
        public bool IsIncoming { get; set; }
        public string CounterpartyFullName { get; set; } = string.Empty;
        public string CounterpartyEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string MessageDetail { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsStarred { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
    }
}
