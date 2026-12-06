namespace MYAcademy_IdentityEmailProject.Models
{
    public class SendBoxMessageViewModel
    {
        public int MessageId { get; set; }
        public string ReceiverFullName { get; set; } = string.Empty;
        public string ReceiverEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string MessageDetail { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsStarred { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
    }
}
