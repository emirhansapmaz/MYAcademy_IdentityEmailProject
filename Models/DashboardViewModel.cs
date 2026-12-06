namespace MYAcademy_IdentityEmailProject.Models
{
    public class DashboardLabelStat
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int Count { get; set; }
        public string ColorHex { get; set; } = "#4D7A5B";
    }

    public class DashboardViewModel
    {
        public string UserFullName { get; set; } = string.Empty;

        // Madde 14 — 6 zorunlu dinamik sayaç
        public int InboxCount { get; set; }
        public int SendBoxCount { get; set; }
        public int UnreadCount { get; set; }
        public int StarredCount { get; set; }
        public int DraftCount { get; set; }
        public int TrashCount { get; set; }

        // Madde 14 — Son 7 günlük mesaj trafiği (Chart.js)
        public List<string> Last7DaysLabels { get; set; } = new();
        public List<int> Last7DaysIncoming { get; set; } = new();
        public List<int> Last7DaysOutgoing { get; set; } = new();

        // Kullanıcıya özel etiket dağılımı ve son gelen mesajlar
        public List<DashboardLabelStat> LabelStats { get; set; } = new();
        public List<InboxMessageViewModel> RecentMessages { get; set; } = new();
    }
}
