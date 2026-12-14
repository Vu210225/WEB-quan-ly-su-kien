using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_quan_ly_su_kien.Models;

namespace Web_quan_ly_su_kien.Controllers
{
    [Authorize]
    public class EventRequestController : Controller
    {
        private readonly Web_quan_ly_su_kienContext _context;

        public EventRequestController(Web_quan_ly_su_kienContext context)
        {
            _context = context;
        }

        // ADMIN: Danh sách yêu cầu thêm / sửa / xóa từ người dùng
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index(string status = "Pending", string requestType = "")
        {
            var query = _context.EventRequest
                .Include(r => r.EventType)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                query = query.Where(r => r.Status == status);
            }

            if (!string.IsNullOrEmpty(requestType))
            {
                query = query.Where(r => r.RequestType == requestType);
            }

            var requests = await query
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.RequestType = requestType;
            ViewBag.PendingCount = await _context.EventRequest.CountAsync(r => r.Status == "Pending");
            ViewBag.ApprovedCount = await _context.EventRequest.CountAsync(r => r.Status == "Approved");
            ViewBag.RejectedCount = await _context.EventRequest.CountAsync(r => r.Status == "Rejected");

            return View(requests);
        }

        // ADMIN: Chi tiết 1 yêu cầu (so sánh dữ liệu hiện tại & đề xuất nếu là Sửa/Xóa)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var req = await _context.EventRequest
                .Include(r => r.EventType)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (req == null)
            {
                return NotFound();
            }

            if (req.RequestType == "Edit" || req.RequestType == "Delete")
            {
                ViewBag.CurrentEvent = await _context.Event
                    .Include(e => e.EventType)
                    .FirstOrDefaultAsync(e => e.Code == req.EventCode);
            }

            return View(req);
        }

        // ADMIN: Phê duyệt yêu cầu (Create / Edit / Delete)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id, string? adminNote)
        {
            var req = await _context.EventRequest.FindAsync(id);
            if (req == null)
            {
                return NotFound();
            }

            if (req.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Yêu cầu này đã được xử lý trước đó.";
                return RedirectToAction(nameof(Index));
            }

            if (req.RequestType == "Create")
            {
                if (await _context.Event.AnyAsync(e => e.Code == req.EventCode))
                {
                    TempData["ErrorMessage"] = $"Không thể duyệt vì mã sự kiện {req.EventCode} đã tồn tại.";
                    return RedirectToAction(nameof(Index));
                }

                var newEvent = new Event
                {
                    Code = req.EventCode,
                    Name = req.ProposedName,
                    EventDate = req.ProposedEventDate,
                    Location = req.ProposedLocation,
                    Description = req.ProposedDescription,
                    ImagePath = req.ProposedImagePath,
                    EventTypeCode = req.ProposedEventTypeCode,
                    CreatedByUserId = req.RequestedByUserId,
                    CreatedByEmail = req.RequestedByEmail,
                    CreatedAt = DateTime.Now,
                    IsCreatedByUser = true
                };
                _context.Event.Add(newEvent);
                TempData["SuccessMessage"] = $"Đã duyệt yêu cầu thêm mới sự kiện {req.EventCode}.";
            }
            else if (req.RequestType == "Edit")
            {
                var existing = await _context.Event.FindAsync(req.EventCode);
                if (existing == null)
                {
                    TempData["ErrorMessage"] = $"Sự kiện {req.EventCode} không còn tồn tại để chỉnh sửa.";
                    return RedirectToAction(nameof(Index));
                }

                existing.Name = req.ProposedName;
                existing.EventDate = req.ProposedEventDate;
                existing.Location = req.ProposedLocation;
                existing.Description = req.ProposedDescription;
                existing.ImagePath = req.ProposedImagePath;
                existing.EventTypeCode = req.ProposedEventTypeCode;
                _context.Event.Update(existing);
                TempData["SuccessMessage"] = $"Đã duyệt yêu cầu chỉnh sửa sự kiện {req.EventCode}.";
            }
            else if (req.RequestType == "Delete")
            {
                var existing = await _context.Event.FindAsync(req.EventCode);
                if (existing != null)
                {
                    _context.Event.Remove(existing);
                }
                TempData["SuccessMessage"] = $"Đã duyệt yêu cầu xóa sự kiện {req.EventCode}.";
            }

            req.Status = "Approved";
            req.ReviewedByEmail = User.Identity?.Name;
            req.ReviewedAt = DateTime.Now;
            req.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
            _context.EventRequest.Update(req);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ADMIN: Từ chối yêu cầu
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id, string? adminNote)
        {
            var req = await _context.EventRequest.FindAsync(id);
            if (req == null)
            {
                return NotFound();
            }

            if (req.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Yêu cầu này đã được xử lý trước đó.";
                return RedirectToAction(nameof(Index));
            }

            req.Status = "Rejected";
            req.ReviewedByEmail = User.Identity?.Name;
            req.ReviewedAt = DateTime.Now;
            req.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? "Yêu cầu bị từ chối bởi Admin." : adminNote.Trim();
            _context.EventRequest.Update(req);

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã từ chối yêu cầu #{req.Id} ({req.EventCode}).";
            return RedirectToAction(nameof(Index));
        }

        // ADMIN: Theo dõi các sự kiện được người dùng thêm mới (đã duyệt & đang chờ duyệt)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UserEvents(string? search)
        {
            var approvedUserEventsQuery = _context.Event
                .Include(e => e.EventType)
                .Include(e => e.FollowedEvents)
                .Where(e => e.IsCreatedByUser);

            if (!string.IsNullOrEmpty(search))
            {
                approvedUserEventsQuery = approvedUserEventsQuery.Where(e =>
                    e.Code.Contains(search) ||
                    (e.Name != null && e.Name.Contains(search)) ||
                    (e.CreatedByEmail != null && e.CreatedByEmail.Contains(search)));
            }

            var approvedUserEvents = await approvedUserEventsQuery
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            var pendingCreateRequests = await _context.EventRequest
                .Include(r => r.EventType)
                .Where(r => r.RequestType == "Create" && r.Status == "Pending")
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.PendingCreateRequests = pendingCreateRequests;

            return View(approvedUserEvents);
        }

        // USER: Xem danh sách yêu cầu thêm/sửa/xóa của bản thân
        public async Task<IActionResult> MyRequests()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var myRequests = await _context.EventRequest
                .Include(r => r.EventType)
                .Where(r => r.RequestedByUserId == userId)
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            return View(myRequests);
        }

        // USER: Hủy yêu cầu đang chờ duyệt của bản thân
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var req = await _context.EventRequest
                .FirstOrDefaultAsync(r => r.Id == id && r.RequestedByUserId == userId && r.Status == "Pending");

            if (req != null)
            {
                _context.EventRequest.Remove(req);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã hủy yêu cầu đối với sự kiện {req.EventCode}.";
            }

            return RedirectToAction(nameof(MyRequests));
        }
    }
}
