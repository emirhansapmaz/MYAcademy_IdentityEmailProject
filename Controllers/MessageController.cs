using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    // Yalnızca oturum açmış kullanıcılar mesaj kutularına erişebilir (Madde 03)
    [Authorize]
    public class MessageController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        // Case Madde 11'de istenen 6 standart etiket sırası
        private static readonly string[] OrderedLabelNames = { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Yardımcı: Tüm kategorileri tek sorguda ID -> Ad sözlüğü olarak getirir
        private async Task<Dictionary<int, string>> GetCategoryMapAsync()
        {
            return await _context.Categories.ToDictionaryAsync(c => c.CategoryId, c => c.CategoryName);
        }

        // Yardımcı: 6 zorunlu etiketi belirlenen sırada getirir
        private async Task<List<Category>> GetOrderedCategoriesAsync()
        {
            var all = await _context.Categories.ToListAsync();
            return OrderedLabelNames
                .Select(name => all.FirstOrDefault(c => string.Equals(c.CategoryName, name, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Category>()
                .ToList();
        }

        // Yardımcı: Verilen e-posta listesi için tek sorguda Email -> "Ad Soyad" sözlüğü döndürür
        private async Task<Dictionary<string, string>> GetUserNameMapAsync(IEnumerable<string?> emails)
        {
            var distinctEmails = emails
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!)
                .Distinct()
                .ToList();

            if (distinctEmails.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            return await _userManager.Users
                .Where(u => u.Email != null && distinctEmails.Contains(u.Email))
                .ToDictionaryAsync(
                    u => u.Email!.ToLower(),
                    u => $"{u.Name} {u.Surname}".Trim()
                );
        }

        // Yardımcı: FK kısıtını bozmamak için mevcut geçerli bir varsayılan CategoryId döndürür
        private async Task<int> GetDefaultCategoryIdAsync()
        {
            var other = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryName == "Diğer");
            if (other != null) return other.CategoryId;

            var first = await _context.Categories.OrderBy(c => c.CategoryId).FirstAsync();
            return first.CategoryId;
        }

        // =========================================================================
        // MADDE 04 — GELEN KUTUSU (INBOX)
        // =========================================================================
        public async Task<IActionResult> Inbox(string? search, string? filter)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            // Aktif kullanıcıya gelen, taslak olmayan ve alıcı tarafından silinmemiş mesajlar
            var messages = await _context.Messages
                .Where(x => x.ReceiverEmail == currentUser.Email
                            && !x.IsDraft
                            && !x.IsDeletedByReceiver
                            && !x.IsHardDeletedByReceiver)
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewBag.TotalCount = messages.Count;
            ViewBag.UnreadCount = messages.Count(x => !x.IsRead);
            ViewBag.StarredCount = messages.Count(x => x.IsStarredByReceiver);
            ViewBag.Search = search;
            ViewBag.Filter = string.IsNullOrWhiteSpace(filter) ? "all" : filter;

            var senderMap = await GetUserNameMapAsync(messages.Select(m => m.SenderMail));
            var categoryMap = await GetCategoryMapAsync();

            var model = messages.Select(m =>
            {
                var key = (m.SenderMail ?? string.Empty).ToLower();
                var fullName = senderMap.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : (m.SenderMail ?? string.Empty);

                string? labelName = m.ReceiverCategoryId.HasValue && categoryMap.TryGetValue(m.ReceiverCategoryId.Value, out var cat)
                    ? cat
                    : null;

                return new InboxMessageViewModel
                {
                    MessageId = m.MessageId,
                    SenderFullName = fullName,
                    SenderMail = m.SenderMail ?? string.Empty,
                    Subject = m.Subject,
                    MessageDetail = m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead,
                    IsStarred = m.IsStarredByReceiver,
                    CategoryId = m.ReceiverCategoryId,
                    CategoryName = labelName
                };
            }).ToList();

            if (string.Equals(filter, "unread", StringComparison.OrdinalIgnoreCase))
            {
                model = model.Where(x => !x.IsRead).ToList();
            }
            else if (string.Equals(filter, "starred", StringComparison.OrdinalIgnoreCase))
            {
                model = model.Where(x => x.IsStarred).ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                model = model.Where(x =>
                    x.SenderFullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.SenderMail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (x.Subject != null && x.Subject.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (x.MessageDetail != null && x.MessageDetail.Contains(term, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            return View(model);
        }

        // =========================================================================
        // MADDE 05 — GÖNDERİLENLER (SENDBOX)
        // =========================================================================
        public async Task<IActionResult> SendBox(string? search, string? filter)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            // Aktif kullanıcının gönderdiği, taslak olmayan ve gönderen tarafından silinmemiş mesajlar
            var messages = await _context.Messages
                .Where(x => x.SenderMail == currentUser.Email
                            && !x.IsDraft
                            && !x.IsDeletedBySender
                            && !x.IsHardDeletedBySender)
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewBag.TotalCount = messages.Count;
            ViewBag.UnreadCount = messages.Count(x => !x.IsRead);
            ViewBag.Search = search;
            ViewBag.Filter = string.IsNullOrWhiteSpace(filter) ? "all" : filter;

            var receiverMap = await GetUserNameMapAsync(messages.Select(m => m.ReceiverEmail));
            var categoryMap = await GetCategoryMapAsync();

            var model = messages.Select(m =>
            {
                var key = (m.ReceiverEmail ?? string.Empty).ToLower();
                var fullName = receiverMap.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : (m.ReceiverEmail ?? string.Empty);

                string? labelName = m.SenderCategoryId.HasValue && categoryMap.TryGetValue(m.SenderCategoryId.Value, out var cat)
                    ? cat
                    : null;

                return new SendBoxMessageViewModel
                {
                    MessageId = m.MessageId,
                    ReceiverFullName = fullName,
                    ReceiverEmail = m.ReceiverEmail ?? string.Empty,
                    Subject = m.Subject,
                    MessageDetail = m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead,
                    IsStarred = m.IsStarredBySender,
                    CategoryId = m.SenderCategoryId,
                    CategoryName = labelName
                };
            }).ToList();

            if (string.Equals(filter, "unread", StringComparison.OrdinalIgnoreCase))
            {
                model = model.Where(x => !x.IsRead).ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                model = model.Where(x =>
                    x.ReceiverFullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.ReceiverEmail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (x.Subject != null && x.Subject.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (x.MessageDetail != null && x.MessageDetail.Contains(term, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            return View(model);
        }

        // =========================================================================
        // MADDE 08 — TASLAKLAR (DRAFTS)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Drafts(string? search)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var drafts = await _context.Messages
                .Where(x => x.SenderMail == currentUser.Email && x.IsDraft)
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewBag.TotalCount = drafts.Count;
            ViewBag.Search = search;

            var receiverMap = await GetUserNameMapAsync(drafts.Select(m => m.ReceiverEmail));

            var model = drafts.Select(m =>
            {
                var key = (m.ReceiverEmail ?? string.Empty).ToLower();
                var fullName = !string.IsNullOrWhiteSpace(m.ReceiverEmail) && receiverMap.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : (string.IsNullOrWhiteSpace(m.ReceiverEmail) ? "(Alıcı belirtilmedi)" : m.ReceiverEmail);

                return new SendBoxMessageViewModel
                {
                    MessageId = m.MessageId,
                    ReceiverFullName = fullName,
                    ReceiverEmail = m.ReceiverEmail ?? string.Empty,
                    Subject = string.IsNullOrWhiteSpace(m.Subject) ? "(Konu yok)" : m.Subject,
                    MessageDetail = m.MessageDetail ?? string.Empty,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead
                };
            }).ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                model = model.Where(x =>
                    x.ReceiverFullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.ReceiverEmail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.Subject.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.MessageDetail.Contains(term, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDraft(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var draft = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && x.IsDraft);
            if (draft == null) return NotFound();

            if (!string.Equals(draft.SenderMail, currentUser.Email, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            _context.Messages.Remove(draft);
            await _context.SaveChangesAsync();

            TempData["InfoMessage"] = "Taslak mesaj silindi.";
            return RedirectToAction(nameof(Drafts));
        }

        // =========================================================================
        // MADDE 09 — YILDIZLI MESAJLAR (STARRED)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Starred(string? search)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var userEmail = currentUser.Email!;

            // Aktif kullanıcının yıldızladığı (gelen veya giden), taslak olmayan ve çöp kutusunda olmayan mesajlar
            var messages = await _context.Messages
                .Where(x => !x.IsDraft && (
                    (x.ReceiverEmail == userEmail && x.IsStarredByReceiver && !x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver) ||
                    (x.SenderMail == userEmail && x.IsStarredBySender && !x.IsDeletedBySender && !x.IsHardDeletedBySender)
                ))
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewBag.TotalCount = messages.Count;
            ViewBag.Search = search;

            var model = await BuildUserMessageItemsAsync(messages, userEmail, search);
            return View(model);
        }

        // Yıldız ekleme / kaldırma — hem AJAX (liste satırı) hem normal POST (detay sayfası) destekler
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStar(int id, string? scope, string? returnUrl)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);
            if (message == null) return NotFound();

            var userEmail = currentUser.Email!;
            bool isIncoming = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
            bool isOutgoing = string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);

            if (!isIncoming && !isOutgoing) return Forbid();

            bool newStarState;
            if (string.Equals(scope, "sendbox", StringComparison.OrdinalIgnoreCase) && isOutgoing)
            {
                message.IsStarredBySender = !message.IsStarredBySender;
                newStarState = message.IsStarredBySender;
            }
            else if (string.Equals(scope, "inbox", StringComparison.OrdinalIgnoreCase) && isIncoming)
            {
                message.IsStarredByReceiver = !message.IsStarredByReceiver;
                newStarState = message.IsStarredByReceiver;
            }
            else if (isIncoming)
            {
                message.IsStarredByReceiver = !message.IsStarredByReceiver;
                newStarState = message.IsStarredByReceiver;
            }
            else
            {
                message.IsStarredBySender = !message.IsStarredBySender;
                newStarState = message.IsStarredBySender;
            }

            await _context.SaveChangesAsync();

            // Liste ekranlarından AJAX ile çağrıldıysa sayfa yenilemeden güncel yıldız sayısını JSON olarak dön
            if (string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            {
                int starredCount = await _context.Messages.CountAsync(x => !x.IsDraft && (
                    (x.ReceiverEmail == userEmail && x.IsStarredByReceiver && !x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver) ||
                    (x.SenderMail == userEmail && x.IsStarredBySender && !x.IsDeletedBySender && !x.IsHardDeletedBySender)
                ));
                return Json(new { success = true, isStarred = newStarState, starredCount });
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(MessageDetail), new { id });
        }

        // =========================================================================
        // MADDE 10 — ÇÖP KUTUSU (SOFT DELETE, RESTORE, HARD DELETE)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Trash(string? search)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var userEmail = currentUser.Email!;

            // Yalnızca aktif kullanıcının çöp kutusuna taşıdığı ve kalıcı silmediği mesajlar
            var messages = await _context.Messages
                .Where(x => !x.IsDraft && (
                    (x.ReceiverEmail == userEmail && x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver) ||
                    (x.SenderMail == userEmail && x.IsDeletedBySender && !x.IsHardDeletedBySender)
                ))
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewBag.TotalCount = messages.Count;
            ViewBag.Search = search;

            var model = await BuildUserMessageItemsAsync(messages, userEmail, search);
            return View(model);
        }

        // Tekil mesajı çöp kutusuna taşı (Soft Delete — diğer kullanıcıyı etkilemez)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToTrash(int id, string? scope)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);
            if (message == null) return NotFound();

            var userEmail = currentUser.Email!;
            bool isIncoming = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
            bool isOutgoing = string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);

            if (!isIncoming && !isOutgoing) return Forbid();

            string redirectAction;
            if (string.Equals(scope, "sendbox", StringComparison.OrdinalIgnoreCase) && isOutgoing)
            {
                message.IsDeletedBySender = true;
                redirectAction = nameof(SendBox);
            }
            else if (string.Equals(scope, "inbox", StringComparison.OrdinalIgnoreCase) && isIncoming)
            {
                message.IsDeletedByReceiver = true;
                redirectAction = nameof(Inbox);
            }
            else if (isIncoming)
            {
                message.IsDeletedByReceiver = true;
                redirectAction = nameof(Inbox);
            }
            else
            {
                message.IsDeletedBySender = true;
                redirectAction = nameof(SendBox);
            }

            await _context.SaveChangesAsync();
            TempData["InfoMessage"] = "Mesaj çöp kutusuna taşındı.";
            return RedirectToAction(redirectAction);
        }

        // Inbox / SendBox araç çubuğundan seçili mesajları toplu çöp kutusuna taşıma
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkMoveToTrash([FromForm] int[] ids, [FromForm] string scope)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            if (ids == null || ids.Length == 0)
            {
                return RedirectToAction(string.Equals(scope, "sendbox", StringComparison.OrdinalIgnoreCase) ? nameof(SendBox) : nameof(Inbox));
            }

            var userEmail = currentUser.Email!;
            var messages = await _context.Messages
                .Where(x => ids.Contains(x.MessageId) && !x.IsDraft)
                .ToListAsync();

            int affected = 0;
            bool isSendBox = string.Equals(scope, "sendbox", StringComparison.OrdinalIgnoreCase);
            foreach (var msg in messages)
            {
                if (isSendBox && string.Equals(msg.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase))
                {
                    msg.IsDeletedBySender = true;
                    affected++;
                }
                else if (!isSendBox && string.Equals(msg.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase))
                {
                    msg.IsDeletedByReceiver = true;
                    affected++;
                }
            }

            if (affected > 0)
            {
                await _context.SaveChangesAsync();
                TempData["InfoMessage"] = $"{affected} mesaj çöp kutusuna taşındı.";
            }

            return RedirectToAction(isSendBox ? nameof(SendBox) : nameof(Inbox));
        }

        // Inbox araç çubuğundan seçili mesajları toplu okundu / okunmadı yapma
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkMarkRead([FromForm] int[] ids, [FromForm] bool isRead)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            if (ids != null && ids.Length > 0)
            {
                var userEmail = currentUser.Email!;
                var messages = await _context.Messages
                    .Where(x => ids.Contains(x.MessageId) && x.ReceiverEmail == userEmail && !x.IsDraft)
                    .ToListAsync();

                foreach (var msg in messages)
                {
                    msg.IsRead = isRead;
                }

                if (messages.Count > 0)
                {
                    await _context.SaveChangesAsync();
                    TempData["InfoMessage"] = $"{messages.Count} mesaj {(isRead ? "okundu" : "okunmadı")} olarak işaretlendi.";
                }
            }

            return RedirectToAction(nameof(Inbox));
        }

        // Çöp kutusundan geri yükleme (yalnızca aktif kullanıcının kendi tarafını geri alır)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreFromTrash(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);
            if (message == null) return NotFound();

            var userEmail = currentUser.Email!;
            bool isIncoming = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
            bool isOutgoing = string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);

            if (!isIncoming && !isOutgoing) return Forbid();

            if (isIncoming && message.IsDeletedByReceiver) message.IsDeletedByReceiver = false;
            if (isOutgoing && message.IsDeletedBySender) message.IsDeletedBySender = false;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Mesaj çöp kutusundan geri yüklendi.";
            return RedirectToAction(nameof(Trash));
        }

        // Çöp kutusundan kalıcı silme:
        // Diğer kullanıcının kopyasını ASLA etkilemez; ancak her iki taraf da kalıcı sildiyse satırı DB'den fiziksel olarak siler.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HardDelete(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);
            if (message == null) return NotFound();

            var userEmail = currentUser.Email!;
            bool isIncoming = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
            bool isOutgoing = string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);

            if (!isIncoming && !isOutgoing) return Forbid();

            if (isIncoming)
            {
                message.IsDeletedByReceiver = true;
                message.IsHardDeletedByReceiver = true;
                message.IsStarredByReceiver = false;
            }
            if (isOutgoing)
            {
                message.IsDeletedBySender = true;
                message.IsHardDeletedBySender = true;
                message.IsStarredBySender = false;
            }

            // İki taraf da kalıcı olarak sildiyse veritabanında gereksiz yer kaplamaması için satırı fiziksel sil
            if (message.IsHardDeletedByReceiver && message.IsHardDeletedBySender)
            {
                _context.Messages.Remove(message);
            }

            await _context.SaveChangesAsync();
            TempData["InfoMessage"] = "Mesaj kalıcı olarak silindi.";
            return RedirectToAction(nameof(Trash));
        }

        // =========================================================================
        // MADDE 11 — KULLANICIYA ÖZEL KATEGORİ VE ETİKETLER
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> ByLabel(int id, string? search)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var category = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null) return NotFound();

            var userEmail = currentUser.Email!;

            // Yalnızca aktif kullanıcının KENDİ atadığı etiket eşleşen, silinmemiş mesajlar
            var messages = await _context.Messages
                .Where(x => !x.IsDraft && (
                    (x.ReceiverEmail == userEmail && !x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver && x.ReceiverCategoryId == id) ||
                    (x.SenderMail == userEmail && !x.IsDeletedBySender && !x.IsHardDeletedBySender && x.SenderCategoryId == id)
                ))
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewBag.CategoryId = category.CategoryId;
            ViewBag.CategoryName = category.CategoryName;
            ViewBag.TotalCount = messages.Count;
            ViewBag.Search = search;

            var model = await BuildUserMessageItemsAsync(messages, userEmail, search);
            return View(model);
        }

        // Mesaja kullanıcıya özel etiket atama / kaldırma (diğer kullanıcının etiketini değiştirmez)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignLabel(int id, int? categoryId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);
            if (message == null) return NotFound();

            var userEmail = currentUser.Email!;
            bool isIncoming = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
            bool isOutgoing = string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);

            if (!isIncoming && !isOutgoing) return Forbid();

            string? chosenLabelName = null;
            if (categoryId.HasValue)
            {
                var category = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryId == categoryId.Value);
                if (category == null) return NotFound();
                chosenLabelName = category.CategoryName;
            }

            // Kullanıcıya özel atama: alıcı ise ReceiverCategoryId, gönderen ise SenderCategoryId güncellenir
            if (isIncoming) message.ReceiverCategoryId = categoryId;
            if (isOutgoing) message.SenderCategoryId = categoryId;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = chosenLabelName != null
                ? $"Mesaja \"{chosenLabelName}\" etiketi atandı."
                : "Mesajın etiketi kaldırıldı.";

            return RedirectToAction(nameof(MessageDetail), new { id });
        }

        // =========================================================================
        // MADDE 06 & 08 — YENİ MESAJ OLUŞTURMA / YANITLA / İLET / TASLAK DÜZENLE
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> CreateMessage(int? replyToId, int? forwardId, int? draftId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var model = new CreateMessageViewModel();

            if (draftId.HasValue)
            {
                var draft = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == draftId.Value && x.IsDraft);
                if (draft == null) return NotFound();

                if (!string.Equals(draft.SenderMail, currentUser.Email, StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                model.DraftId = draft.MessageId;
                model.ReceiverEmail = draft.ReceiverEmail ?? string.Empty;
                model.Subject = draft.Subject ?? string.Empty;
                model.MessageDetail = draft.MessageDetail ?? string.Empty;
                ViewBag.ComposeMode = "Taslağı Düzenle";
                return View(model);
            }

            var sourceId = replyToId ?? forwardId;
            if (sourceId.HasValue)
            {
                var original = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == sourceId.Value && !x.IsDraft);
                if (original == null) return NotFound();

                bool isIncoming = string.Equals(original.ReceiverEmail, currentUser.Email, StringComparison.OrdinalIgnoreCase);
                bool isOutgoing = string.Equals(original.SenderMail, currentUser.Email, StringComparison.OrdinalIgnoreCase);
                if (!isIncoming && !isOutgoing) return Forbid();

                if (replyToId.HasValue)
                {
                    model.ReceiverEmail = isIncoming ? original.SenderMail : original.ReceiverEmail;
                    model.Subject = original.Subject.StartsWith("Re:", StringComparison.OrdinalIgnoreCase)
                        ? original.Subject
                        : $"Re: {original.Subject}";
                    model.MessageDetail = $"\n\n--- Orijinal Mesaj ---\nGönderen: {original.SenderMail}\nTarih: {original.SendDate:dd.MM.yyyy HH:mm}\n\n{original.MessageDetail}";
                    ViewBag.ComposeMode = "Mesajı Yanıtla";
                }
                else if (forwardId.HasValue)
                {
                    model.Subject = original.Subject.StartsWith("Fwd:", StringComparison.OrdinalIgnoreCase)
                        ? original.Subject
                        : $"Fwd: {original.Subject}";
                    model.MessageDetail = $"\n\n--- İletilen Mesaj ---\nGönderen: {original.SenderMail}\nAlıcı: {original.ReceiverEmail}\nTarih: {original.SendDate:dd.MM.yyyy HH:mm}\nKonu: {original.Subject}\n\n{original.MessageDetail}";
                    ViewBag.ComposeMode = "Mesajı İlet";
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(CreateMessageViewModel model, string? submitType)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            int defaultCategoryId = await GetDefaultCategoryIdAsync();

            // TASLAK KAYDETME AKIŞI (Madde 08)
            if (string.Equals(submitType, "draft", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.Clear();
                var receiverText = model.ReceiverEmail?.Trim() ?? string.Empty;
                var subjectText = model.Subject?.Trim() ?? string.Empty;
                var detailText = model.MessageDetail?.Trim() ?? string.Empty;

                if (string.IsNullOrEmpty(receiverText) && string.IsNullOrEmpty(subjectText) && string.IsNullOrEmpty(detailText))
                {
                    ModelState.AddModelError(string.Empty, "Taslak kaydetmek için en az bir alan doldurmalısınız.");
                    if (model.DraftId.HasValue) ViewBag.ComposeMode = "Taslağı Düzenle";
                    return View(model);
                }

                if (model.DraftId.HasValue)
                {
                    var existingDraft = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == model.DraftId.Value && x.IsDraft);
                    if (existingDraft == null) return NotFound();

                    if (!string.Equals(existingDraft.SenderMail, currentUser.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        return Forbid();
                    }

                    existingDraft.ReceiverEmail = receiverText;
                    existingDraft.Subject = subjectText;
                    existingDraft.MessageDetail = detailText;
                    existingDraft.SendDate = DateTime.Now;
                }
                else
                {
                    var draft = new Message
                    {
                        SenderMail = currentUser.Email!,
                        ReceiverEmail = receiverText,
                        Subject = subjectText,
                        MessageDetail = detailText,
                        SendDate = DateTime.Now,
                        IsRead = false,
                        CategoryId = defaultCategoryId,
                        IsDraft = true
                    };
                    _context.Messages.Add(draft);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Mesaj taslak olarak kaydedildi.";
                return RedirectToAction(nameof(Drafts));
            }

            // NORMAL GÖNDERİM AKIŞI (Madde 06 & Taslaktan Gönderme)
            if (!ModelState.IsValid)
            {
                if (model.DraftId.HasValue) ViewBag.ComposeMode = "Taslağı Düzenle";
                return View(model);
            }

            var receiver = await _userManager.FindByEmailAsync(model.ReceiverEmail.Trim());
            if (receiver == null)
            {
                ModelState.AddModelError(nameof(model.ReceiverEmail), "Bu e-posta adresine kayıtlı bir kullanıcı bulunamadı.");
                if (model.DraftId.HasValue) ViewBag.ComposeMode = "Taslağı Düzenle";
                return View(model);
            }

            if (model.DraftId.HasValue)
            {
                var existingDraft = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == model.DraftId.Value && x.IsDraft);
                if (existingDraft == null) return NotFound();

                if (!string.Equals(existingDraft.SenderMail, currentUser.Email, StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                existingDraft.ReceiverEmail = receiver.Email!;
                existingDraft.Subject = model.Subject.Trim();
                existingDraft.MessageDetail = model.MessageDetail.Trim();
                existingDraft.SendDate = DateTime.Now;
                existingDraft.IsRead = false;
                existingDraft.IsDraft = false;
            }
            else
            {
                var message = new Message
                {
                    SenderMail = currentUser.Email!,
                    ReceiverEmail = receiver.Email!,
                    Subject = model.Subject.Trim(),
                    MessageDetail = model.MessageDetail.Trim(),
                    SendDate = DateTime.Now,
                    IsRead = false,
                    CategoryId = defaultCategoryId,
                    IsDraft = false
                };
                _context.Messages.Add(message);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Mesajınız {receiver.Name} {receiver.Surname} ({receiver.Email}) kullanıcısına başarıyla gönderildi.";
            return RedirectToAction(nameof(SendBox));
        }

        // =========================================================================
        // MADDE 07 — MESAJ DETAY İŞLEMLERİ
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> MessageDetail(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id);
            if (message == null) return NotFound();

            var userEmail = currentUser.Email!;

            if (message.IsDraft)
            {
                if (string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase))
                {
                    return RedirectToAction(nameof(CreateMessage), new { draftId = message.MessageId });
                }
                return Forbid();
            }

            bool isIncoming = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase) && !message.IsHardDeletedByReceiver;
            bool isOutgoing = string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase) && !message.IsHardDeletedBySender;

            if (!isIncoming && !isOutgoing)
            {
                bool ownsHardDeleted = string.Equals(message.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase)
                                       || string.Equals(message.SenderMail, userEmail, StringComparison.OrdinalIgnoreCase);
                return ownsHardDeleted ? NotFound() : Forbid();
            }

            if (isIncoming && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var senderUser = await _userManager.FindByEmailAsync(message.SenderMail);
            var receiverUser = await _userManager.FindByEmailAsync(message.ReceiverEmail);
            var categories = await GetOrderedCategoriesAsync();
            var categoryMap = categories.ToDictionary(c => c.CategoryId, c => c.CategoryName);

            int? userCategoryId = isIncoming ? message.ReceiverCategoryId : message.SenderCategoryId;
            string? userCategoryName = userCategoryId.HasValue && categoryMap.TryGetValue(userCategoryId.Value, out var catName)
                ? catName
                : null;

            var model = new MessageDetailViewModel
            {
                MessageId = message.MessageId,
                SenderFullName = senderUser != null ? $"{senderUser.Name} {senderUser.Surname}".Trim() : message.SenderMail,
                SenderMail = message.SenderMail,
                ReceiverFullName = receiverUser != null ? $"{receiverUser.Name} {receiverUser.Surname}".Trim() : message.ReceiverEmail,
                ReceiverEmail = message.ReceiverEmail,
                Subject = message.Subject,
                MessageDetail = message.MessageDetail,
                SendDate = message.SendDate,
                IsRead = message.IsRead,
                IsStarred = isIncoming ? message.IsStarredByReceiver : message.IsStarredBySender,
                IsDeleted = isIncoming ? message.IsDeletedByReceiver : message.IsDeletedBySender,
                CategoryId = userCategoryId,
                CategoryName = userCategoryName,
                IsIncoming = isIncoming
            };

            ViewBag.Categories = categories;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsUnread(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return Challenge();

            var message = await _context.Messages.FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);
            if (message == null) return NotFound();

            if (!string.Equals(message.ReceiverEmail, currentUser.Email, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            message.IsRead = false;
            await _context.SaveChangesAsync();

            TempData["InfoMessage"] = "Mesaj okunmadı olarak işaretlendi.";
            return RedirectToAction(nameof(Inbox));
        }

        // Ortak yardımcı: Yıldızlı, Çöp Kutusu ve Etiket listelerini UserMessageItemViewModel'e çevirir
        private async Task<List<UserMessageItemViewModel>> BuildUserMessageItemsAsync(List<Message> messages, string userEmail, string? search)
        {
            var counterpartyEmails = messages.Select(m =>
                string.Equals(m.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase)
                    ? m.SenderMail
                    : m.ReceiverEmail);

            var userMap = await GetUserNameMapAsync(counterpartyEmails);
            var categoryMap = await GetCategoryMapAsync();

            var items = messages.Select(m =>
            {
                bool isIncoming = string.Equals(m.ReceiverEmail, userEmail, StringComparison.OrdinalIgnoreCase);
                var cpEmail = isIncoming ? m.SenderMail : m.ReceiverEmail;
                var key = (cpEmail ?? string.Empty).ToLower();
                var cpName = userMap.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : (cpEmail ?? string.Empty);

                int? userCatId = isIncoming ? m.ReceiverCategoryId : m.SenderCategoryId;
                string? userCatName = userCatId.HasValue && categoryMap.TryGetValue(userCatId.Value, out var catName)
                    ? catName
                    : null;

                return new UserMessageItemViewModel
                {
                    MessageId = m.MessageId,
                    IsIncoming = isIncoming,
                    CounterpartyFullName = cpName,
                    CounterpartyEmail = cpEmail ?? string.Empty,
                    Subject = m.Subject,
                    MessageDetail = m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead,
                    IsStarred = isIncoming ? m.IsStarredByReceiver : m.IsStarredBySender,
                    CategoryId = userCatId,
                    CategoryName = userCatName
                };
            }).ToList();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                items = items.Where(x =>
                    x.CounterpartyFullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.CounterpartyEmail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (x.Subject != null && x.Subject.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (x.MessageDetail != null && x.MessageDetail.Contains(term, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            return items;
        }
    }
}
