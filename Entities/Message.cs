namespace MYAcademy_IdentityEmailProject.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string ReceiverEmail { get; set; }
        public string SenderMail { get; set; }
        public string Subject { get; set; }
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; }
        public bool IsRead { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        public bool IsDraft { get; set; }
        public bool IsStarredBySender { get; set; }
        public bool IsStarredByReceiver { get; set; }

        public bool IsDeletedBySender { get; set; }
        public bool IsDeletedByReceiver { get; set; }

        public bool IsHardDeletedBySender { get; set; }
        public bool IsHardDeletedByReceiver { get; set; }

        public int? SenderCategoryId { get; set; }
        public int? ReceiverCategoryId { get; set; }
    }
}
