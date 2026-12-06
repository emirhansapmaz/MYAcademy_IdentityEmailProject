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
        // Madde 09 — Yıldızlı (gönderen ve alıcı birbirinden bağımsız yıldızlar)
        public bool IsStarredBySender { get; set; }
        public bool IsStarredByReceiver { get; set; }

        // Madde 10 — Çöp Kutusu (Soft Delete: çöp kutusuna taşı / geri yükle)
        public bool IsDeletedBySender { get; set; }
        public bool IsDeletedByReceiver { get; set; }

        // Madde 10 — Kalıcı Silme (Çöp kutusundan kalıcı silince diğer kullanıcı yine kaybetmez;
        // ancak İKİ TARAF DA kalıcı silerse satır veritabanından fiziksel olarak silinir!)
        public bool IsHardDeletedBySender { get; set; }
        public bool IsHardDeletedByReceiver { get; set; }

        // Madde 11 — Kullanıcıya Özel Etiket (İş, Kişisel, Önemli, Eğitim, Finans, Diğer)
        public int? SenderCategoryId { get; set; }
        public int? ReceiverCategoryId { get; set; }
    }
}
