using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    // Madde 14 — Aktif kullanıcıya özel dinamik istatistikler ve son 7 günlük mesaj trafiği
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        private static readonly string[] OrderedLabelNames = { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };

        public DashboardController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrWhiteSpace(currentUser.Email))
            {
                return Challenge();
            }

            var userEmail = currentUser.Email;
            var tr = new CultureInfo("tr-TR");

            // Aktif kullanıcıyla ilgili tüm mesajları tek sorguda çekip tüm istatistikleri tutarlı biçimde hesaplıyoruz
            var userMessages = await _context.Messages
                .Where(x => x.ReceiverEmail == userEmail || x.SenderMail == userEmail)
                .ToListAsync();

            bool IsReceiver(Message m) => string.Equals(m.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
            bool IsSender(Message m) => string.Equals(m.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);

            var inboxMessages = userMessages
                .Where(m => IsReceiver(m) && !m.IsDraft && !m.IsDeletedByReceiver && !m.IsHardDeletedByReceiver)
                .OrderByDescending(m => m.SendDate)
                .ToList();

            var sentMessages = userMessages
                .Where(m => IsSender(m) && !m.IsDraft && !m.IsDeletedBySender && !m.IsHardDeletedBySender)
                .ToList();

            var draftMessages = userMessages
                .Where(m => IsSender(m) && m.IsDraft)
                .ToList();

            var starredMessages = userMessages
                .Where(m => !m.IsDraft && (
                    (IsReceiver(m) && m.IsStarredByReceiver && !m.IsDeletedByReceiver && !m.IsHardDeletedByReceiver) ||
                    (IsSender(m) && m.IsStarredBySender && !m.IsDeletedBySender && !m.IsHardDeletedBySender)
                ))
                .ToList();

            var trashMessages = userMessages
                .Where(m => !m.IsDraft && (
                    (IsReceiver(m) && m.IsDeletedByReceiver && !m.IsHardDeletedByReceiver) ||
                    (IsSender(m) && m.IsDeletedBySender && !m.IsHardDeletedBySender)
                ))
                .ToList();

            // Son 7 gün (bugün dahil) gelen & gönderilen mesaj trafiği
            var today = DateTime.Today;
            var labels = new List<string>();
            var incomingSeries = new List<int>();
            var outgoingSeries = new List<int>();

            for (int offset = 6; offset >= 0; offset--)
            {
                var day = today.AddDays(-offset);
                labels.Add(offset == 0 ? "Bugün" : day.ToString("d MMM", tr));

                incomingSeries.Add(inboxMessages.Count(m => m.SendDate.Date == day));
                outgoingSeries.Add(sentMessages.Count(m => m.SendDate.Date == day));
            }

            // Kullanıcıya özel 6 etiket dağılımı
            var allCategories = await _context.Categories.ToListAsync();
            var categoryMap = allCategories.ToDictionary(c => c.CategoryId, c => c.CategoryName);
            var orderedCategories = OrderedLabelNames
                .Select(name => allCategories.FirstOrDefault(c => string.Equals(c.CategoryName, name, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Category>()
                .ToList();

            var labelStats = orderedCategories.Select(cat => new DashboardLabelStat
            {
                CategoryId = cat.CategoryId,
                CategoryName = cat.CategoryName,
                ColorHex = GetLabelColor(cat.CategoryName),
                Count = userMessages.Count(m => !m.IsDraft && (
                    (IsReceiver(m) && !m.IsDeletedByReceiver && !m.IsHardDeletedByReceiver && m.ReceiverCategoryId == cat.CategoryId) ||
                    (IsSender(m) && !m.IsDeletedBySender && !m.IsHardDeletedBySender && m.SenderCategoryId == cat.CategoryId)
                ))
            }).ToList();

            // Son gelen 5 mesaj (gönderenlerin gerçek Ad Soyad bilgisiyle)
            var recentRaw = inboxMessages.Take(5).ToList();
            var recentEmails = recentRaw
                .Select(m => m.SenderMail)
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct()
                .ToList();

            var senderMap = recentEmails.Count > 0
                ? await _userManager.Users
                    .Where(u => u.Email != null && recentEmails.Contains(u.Email))
                    .ToDictionaryAsync(u => u.Email!.ToLower(), u => $"{u.Name} {u.Surname}".Trim())
                : new Dictionary<string, string>();

            var recentMessages = recentRaw.Select(m =>
            {
                var key = (m.SenderMail ?? string.Empty).ToLower();
                var senderName = senderMap.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : (m.SenderMail ?? string.Empty);

                string? catName = m.ReceiverCategoryId.HasValue && categoryMap.TryGetValue(m.ReceiverCategoryId.Value, out var cn)
                    ? cn
                    : null;

                return new InboxMessageViewModel
                {
                    MessageId = m.MessageId,
                    SenderFullName = senderName,
                    SenderMail = m.SenderMail ?? string.Empty,
                    Subject = m.Subject,
                    MessageDetail = m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead,
                    IsStarred = m.IsStarredByReceiver,
                    CategoryId = m.ReceiverCategoryId,
                    CategoryName = catName
                };
            }).ToList();

            var viewModel = new DashboardViewModel
            {
                UserFullName = $"{currentUser.Name} {currentUser.Surname}".Trim(),
                InboxCount = inboxMessages.Count,
                SendBoxCount = sentMessages.Count,
                UnreadCount = inboxMessages.Count(m => !m.IsRead),
                StarredCount = starredMessages.Count,
                DraftCount = draftMessages.Count,
                TrashCount = trashMessages.Count,
                Last7DaysLabels = labels,
                Last7DaysIncoming = incomingSeries,
                Last7DaysOutgoing = outgoingSeries,
                LabelStats = labelStats,
                RecentMessages = recentMessages
            };

            return View(viewModel);
        }

        private static string GetLabelColor(string name) => name.Trim().ToLower(new CultureInfo("tr-TR")) switch
        {
            "iş" => "#4D7A5B",
            "kişisel" => "#D69469",
            "önemli" => "#C77565",
            "eğitim" => "#4B6672",
            "finans" => "#B38E2F",
            "diğer" => "#8A857B",
            _ => "#6E9B79"
        };
    }
}
