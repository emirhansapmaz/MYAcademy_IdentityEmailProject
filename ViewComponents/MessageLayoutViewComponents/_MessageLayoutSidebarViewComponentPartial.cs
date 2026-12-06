using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.ViewComponents.MessageLayoutViewComponents
{
    public class SidebarLabelItem
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class _MessageLayoutSidebarViewComponentPartial : ViewComponent
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        private static readonly string[] OrderedLabelNames = { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };

        public _MessageLayoutSidebarViewComponentPartial(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var currentUser = await _userManager.GetUserAsync(UserClaimsPrincipal);

            int unreadCount = 0;
            int draftCount = 0;
            int starredCount = 0;
            int trashCount = 0;
            int totalActiveMessages = 0;
            var labelItems = new List<SidebarLabelItem>();

            var allCategories = await _context.Categories.ToListAsync();
            var orderedCategories = OrderedLabelNames
                .Select(name => allCategories.FirstOrDefault(c => string.Equals(c.CategoryName, name, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Category>()
                .ToList();

            if (currentUser != null && !string.IsNullOrWhiteSpace(currentUser.Email))
            {
                var email = currentUser.Email;

                unreadCount = await _context.Messages.CountAsync(x =>
                    x.ReceiverEmail == email && !x.IsRead && !x.IsDraft && !x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver);

                draftCount = await _context.Messages.CountAsync(x =>
                    x.SenderMail == email && x.IsDraft);

                starredCount = await _context.Messages.CountAsync(x => !x.IsDraft && (
                    (x.ReceiverEmail == email && x.IsStarredByReceiver && !x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver) ||
                    (x.SenderMail == email && x.IsStarredBySender && !x.IsDeletedBySender && !x.IsHardDeletedBySender)
                ));

                trashCount = await _context.Messages.CountAsync(x => !x.IsDraft && (
                    (x.ReceiverEmail == email && x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver) ||
                    (x.SenderMail == email && x.IsDeletedBySender && !x.IsHardDeletedBySender)
                ));

                // Kullanıcıya ait aktif (silinmemiş, taslak olmayan) mesajların etiket sayılarını tek seferde hesapla
                var activeMessages = await _context.Messages
                    .Where(x => !x.IsDraft && (
                        (x.ReceiverEmail == email && !x.IsDeletedByReceiver && !x.IsHardDeletedByReceiver) ||
                        (x.SenderMail == email && !x.IsDeletedBySender && !x.IsHardDeletedBySender)
                    ))
                    .Select(x => new
                    {
                        x.ReceiverEmail,
                        x.SenderMail,
                        x.IsDeletedByReceiver,
                        x.IsHardDeletedByReceiver,
                        x.IsDeletedBySender,
                        x.IsHardDeletedBySender,
                        x.ReceiverCategoryId,
                        x.SenderCategoryId
                    })
                    .ToListAsync();

                totalActiveMessages = activeMessages.Count;

                foreach (var cat in orderedCategories)
                {
                    int catCount = activeMessages.Count(m =>
                        (string.Equals(m.ReceiverEmail, email, StringComparison.OrdinalIgnoreCase)
                         && !m.IsDeletedByReceiver && !m.IsHardDeletedByReceiver
                         && m.ReceiverCategoryId == cat.CategoryId)
                        ||
                        (string.Equals(m.SenderMail, email, StringComparison.OrdinalIgnoreCase)
                         && !m.IsDeletedBySender && !m.IsHardDeletedBySender
                         && m.SenderCategoryId == cat.CategoryId)
                    );

                    labelItems.Add(new SidebarLabelItem
                    {
                        CategoryId = cat.CategoryId,
                        CategoryName = cat.CategoryName,
                        Count = catCount
                    });
                }
            }
            else
            {
                foreach (var cat in orderedCategories)
                {
                    labelItems.Add(new SidebarLabelItem
                    {
                        CategoryId = cat.CategoryId,
                        CategoryName = cat.CategoryName,
                        Count = 0
                    });
                }
            }

            ViewBag.UnreadCount = unreadCount;
            ViewBag.DraftCount = draftCount;
            ViewBag.StarredCount = starredCount;
            ViewBag.TrashCount = trashCount;
            ViewBag.TotalActiveMessages = totalActiveMessages;
            ViewBag.SidebarLabels = labelItems;
            ViewBag.ActiveController = ViewContext.RouteData.Values["controller"]?.ToString() ?? string.Empty;
            ViewBag.ActiveAction = ViewContext.RouteData.Values["action"]?.ToString() ?? string.Empty;
            ViewBag.ActiveRouteId = ViewContext.RouteData.Values["id"]?.ToString() ?? string.Empty;
            return View();
        }
    }
}
