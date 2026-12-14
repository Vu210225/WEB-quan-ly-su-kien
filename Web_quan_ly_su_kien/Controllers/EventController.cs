using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_quan_ly_su_kien.Models;

[Authorize]
public class EventController : Controller
{
    private readonly Web_quan_ly_su_kienContext _context;
    private readonly IWebHostEnvironment _env;
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp"];
    private const long MaxImageBytes = 5 * 1024 * 1024; // 5MB

    public EventController(Web_quan_ly_su_kienContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // GET: Event
    public async Task<IActionResult> Index(string searchString, string sapxep, int pageNumber = 1)
    {
        var eventList = _context.Event.Include(e => e.EventType).AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            eventList = eventList.Where(e =>
                e.Code.Contains(searchString) ||
                (e.Name != null && e.Name.Contains(searchString)) ||
                (e.Location != null && e.Location.Contains(searchString)) ||
                (e.Description != null && e.Description.Contains(searchString)));
        }
        ViewBag.SearchString = searchString;

        switch (sapxep)
        {
            case "code_asc":
                eventList = eventList.OrderBy(e => e.Code);
                break;
            case "code_desc":
                eventList = eventList.OrderByDescending(e => e.Code);
                break;
            case "name_asc":
                eventList = eventList.OrderBy(e => e.Name);
                break;
            case "name_desc":
                eventList = eventList.OrderByDescending(e => e.Name);
                break;
            case "date_asc":
                eventList = eventList.OrderBy(e => e.EventDate);
                break;
            case "date_desc":
                eventList = eventList.OrderByDescending(e => e.EventDate);
                break;
            default:
                eventList = eventList.OrderBy(e => e.Code);
                break;
        }
        ViewBag.SortOrder = sapxep;

        int pageSize = 5;
        int tong_sp = await eventList.CountAsync();
        int tong_so_trang = (int)Math.Ceiling((double)tong_sp / pageSize);
        if (pageNumber < 1) pageNumber = 1;
        if (tong_so_trang > 0 && pageNumber > tong_so_trang) pageNumber = tong_so_trang;
        int start = (pageNumber - 1) * pageSize;

        var result = await eventList.Skip(start).Take(pageSize).ToListAsync();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var followedCodes = string.IsNullOrEmpty(userId)
            ? new HashSet<string>()
            : await _context.FollowedEvent
                .Where(f => f.UserId == userId)
                .Select(f => f.EventCode)
                .ToHashSetAsync();

        ViewBag.FollowedCodes = followedCodes;
        ViewBag.CurrentPage = pageNumber;
        ViewBag.TotalPages = tong_so_trang;
        ViewBag.TotalItems = tong_sp;

        return View(result);
    }

    // GET: Event/Followed
    public async Task<IActionResult> Followed()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var followedEvents = await _context.FollowedEvent
            .Where(f => f.UserId == userId)
            .Include(f => f.Event)
                .ThenInclude(e => e!.EventType)
            .OrderByDescending(f => f.FollowedAt)
            .ToListAsync();

        return View(followedEvents);
    }

    // POST: Event/Follow/EV001
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Follow(string? id, string? returnUrl = null)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var ev = await _context.Event.FindAsync(id);
        if (ev == null)
        {
            return NotFound();
        }

        var alreadyFollowed = await _context.FollowedEvent
            .AnyAsync(f => f.UserId == userId && f.EventCode == id);

        if (!alreadyFollowed)
        {
            _context.FollowedEvent.Add(new FollowedEvent
            {
                UserId = userId,
                EventCode = id,
                FollowedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã theo dõi sự kiện {ev.Code} - {ev.Name}.";
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(Index));
    }

    // POST: Event/Unfollow/EV001
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unfollow(string? id, string? returnUrl = null)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var followRecord = await _context.FollowedEvent
            .FirstOrDefaultAsync(f => f.UserId == userId && f.EventCode == id);

        if (followRecord != null)
        {
            _context.FollowedEvent.Remove(followRecord);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã xóa sự kiện {id} khỏi danh sách theo dõi.";
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction(nameof(Followed));
    }

    // GET: Event/Details/EV001
    public async Task<IActionResult> Details(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var ev = await _context.Event
            .Include(e => e.EventType)
            .FirstOrDefaultAsync(m => m.Code == id);
        if (ev == null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ViewBag.IsFollowed = !string.IsNullOrEmpty(userId) &&
            await _context.FollowedEvent.AnyAsync(f => f.UserId == userId && f.EventCode == ev.Code);

        return View(ev);
    }

    // GET: Event/Create
    public async Task<IActionResult> Create()
    {
        ViewBag.EventTypeCode = new SelectList(_context.EventType.OrderBy(t => t.Code), "Code", "Name");
        var suggestedCode = await GenerateNextEventCodeAsync();
        return View(new Event { Code = suggestedCode, EventDate = DateTime.Today });
    }

    // POST: Event/Create
    // Admin -> thêm trực tiếp; Người dùng -> gửi yêu cầu chờ Admin xét duyệt
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Code,Name,EventDate,Location,Description,EventTypeCode")] Event ev, IFormFile? imageFile)
    {
        ev.Code = (ev.Code ?? string.Empty).Trim().ToUpper();

        if (await _context.Event.AnyAsync(e => e.Code == ev.Code))
        {
            ModelState.AddModelError(nameof(ev.Code), "Mã sự kiện này đã tồn tại.");
        }
        else if (await _context.EventRequest.AnyAsync(r => r.EventCode == ev.Code && r.RequestType == "Create" && r.Status == "Pending"))
        {
            ModelState.AddModelError(nameof(ev.Code), "Mã sự kiện này đang có yêu cầu thêm mới chờ xét duyệt.");
        }

        var (savedImagePath, imageError) = await SaveEventImageAsync(imageFile);
        if (!string.IsNullOrEmpty(imageError))
        {
            ModelState.AddModelError("imageFile", imageError);
        }

        if (ModelState.IsValid)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var userEmail = User.Identity?.Name ?? string.Empty;

            if (User.IsInRole("Admin"))
            {
                ev.ImagePath = savedImagePath;
                ev.CreatedByUserId = userId;
                ev.CreatedByEmail = userEmail;
                ev.CreatedAt = DateTime.Now;
                ev.IsCreatedByUser = false;

                _context.Add(ev);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Thêm sự kiện {ev.Code} thành công.";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                var request = new EventRequest
                {
                    RequestType = "Create",
                    Status = "Pending",
                    EventCode = ev.Code,
                    ProposedName = ev.Name,
                    ProposedEventDate = ev.EventDate,
                    ProposedLocation = ev.Location,
                    ProposedDescription = ev.Description,
                    ProposedImagePath = savedImagePath,
                    ProposedEventTypeCode = ev.EventTypeCode,
                    RequestedByUserId = userId,
                    RequestedByEmail = userEmail,
                    RequestedAt = DateTime.Now
                };

                _context.EventRequest.Add(request);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã gửi yêu cầu thêm sự kiện {ev.Code}. Vui lòng chờ Admin xét duyệt.";
                return RedirectToAction("MyRequests", "EventRequest");
            }
        }

        ViewBag.EventTypeCode = new SelectList(_context.EventType.OrderBy(t => t.Code), "Code", "Name", ev.EventTypeCode);
        return View(ev);
    }

    // GET: Event/Edit/EV001
    public async Task<IActionResult> Edit(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var ev = await _context.Event.FindAsync(id);
        if (ev == null)
        {
            return NotFound();
        }
        ViewBag.EventTypeCode = new SelectList(_context.EventType.OrderBy(t => t.Code), "Code", "Name", ev.EventTypeCode);
        return View(ev);
    }

    // POST: Event/Edit/EV001
    // Admin -> sửa trực tiếp; Người dùng -> gửi yêu cầu chờ Admin xét duyệt
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string? id, [Bind("Code,Name,EventDate,Location,Description,ImagePath,EventTypeCode")] Event ev, IFormFile? imageFile)
    {
        if (id != ev.Code)
        {
            return NotFound();
        }

        var existing = await _context.Event.FindAsync(ev.Code);
        if (existing == null)
        {
            return NotFound();
        }

        var (savedImagePath, imageError) = await SaveEventImageAsync(imageFile);
        if (!string.IsNullOrEmpty(imageError))
        {
            ModelState.AddModelError("imageFile", imageError);
        }

        if (ModelState.IsValid)
        {
            var finalImagePath = !string.IsNullOrEmpty(savedImagePath) ? savedImagePath : existing.ImagePath;

            if (User.IsInRole("Admin"))
            {
                existing.Name = ev.Name;
                existing.EventDate = ev.EventDate;
                existing.Location = ev.Location;
                existing.Description = ev.Description;
                existing.ImagePath = finalImagePath;
                existing.EventTypeCode = ev.EventTypeCode;

                _context.Update(existing);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Cập nhật sự kiện {ev.Code} thành công.";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
                var userEmail = User.Identity?.Name ?? string.Empty;

                var request = new EventRequest
                {
                    RequestType = "Edit",
                    Status = "Pending",
                    EventCode = ev.Code,
                    ProposedName = ev.Name,
                    ProposedEventDate = ev.EventDate,
                    ProposedLocation = ev.Location,
                    ProposedDescription = ev.Description,
                    ProposedImagePath = finalImagePath,
                    ProposedEventTypeCode = ev.EventTypeCode,
                    RequestedByUserId = userId,
                    RequestedByEmail = userEmail,
                    RequestedAt = DateTime.Now
                };

                _context.EventRequest.Add(request);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã gửi yêu cầu chỉnh sửa sự kiện {ev.Code}. Vui lòng chờ Admin xét duyệt.";
                return RedirectToAction("MyRequests", "EventRequest");
            }
        }

        ev.ImagePath = existing.ImagePath;
        ViewBag.EventTypeCode = new SelectList(_context.EventType.OrderBy(t => t.Code), "Code", "Name", ev.EventTypeCode);
        return View(ev);
    }

    // GET: Event/Delete/EV001
    public async Task<IActionResult> Delete(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var ev = await _context.Event
            .Include(e => e.EventType)
            .FirstOrDefaultAsync(m => m.Code == id);
        if (ev == null)
        {
            return NotFound();
        }

        return View(ev);
    }

    // POST: Event/Delete/EV001
    // Admin -> xóa trực tiếp; Người dùng -> gửi yêu cầu xóa chờ Admin xét duyệt
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var ev = await _context.Event.FindAsync(id);
        if (ev == null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (User.IsInRole("Admin"))
        {
            _context.Event.Remove(ev);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Xóa sự kiện {ev.Code} thành công.";
            return RedirectToAction(nameof(Index));
        }
        else
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var userEmail = User.Identity?.Name ?? string.Empty;

            var alreadyPending = await _context.EventRequest.AnyAsync(r =>
                r.EventCode == ev.Code &&
                r.RequestType == "Delete" &&
                r.Status == "Pending" &&
                r.RequestedByUserId == userId);

            if (!alreadyPending)
            {
                var request = new EventRequest
                {
                    RequestType = "Delete",
                    Status = "Pending",
                    EventCode = ev.Code,
                    ProposedName = ev.Name,
                    ProposedEventDate = ev.EventDate,
                    ProposedLocation = ev.Location,
                    ProposedDescription = ev.Description,
                    ProposedImagePath = ev.ImagePath,
                    ProposedEventTypeCode = ev.EventTypeCode,
                    RequestedByUserId = userId,
                    RequestedByEmail = userEmail,
                    RequestedAt = DateTime.Now
                };

                _context.EventRequest.Add(request);
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"Đã gửi yêu cầu xóa sự kiện {ev.Code}. Vui lòng chờ Admin xét duyệt.";
            return RedirectToAction("MyRequests", "EventRequest");
        }
    }

    private async Task<(string? Path, string? Error)> SaveEventImageAsync(IFormFile? imageFile)
    {
        if (imageFile == null || imageFile.Length == 0)
        {
            return (null, null);
        }

        var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
        {
            return (null, "Chỉ hỗ trợ tệp hình ảnh (.jpg, .jpeg, .png, .gif, .webp).");
        }

        if (imageFile.Length > MaxImageBytes)
        {
            return (null, "Kích thước hình ảnh không được vượt quá 5MB.");
        }

        var webRoot = string.IsNullOrEmpty(_env.WebRootPath)
            ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot")
            : _env.WebRootPath;

        var uploadDir = Path.Combine(webRoot, "uploads", "events");
        Directory.CreateDirectory(uploadDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await imageFile.CopyToAsync(stream);

        return ($"/uploads/events/{fileName}", null);
    }

    private async Task<string> GenerateNextEventCodeAsync()
    {
        var eventCodes = await _context.Event
            .Where(e => e.Code.StartsWith("EV"))
            .Select(e => e.Code)
            .ToListAsync();

        var pendingCodes = await _context.EventRequest
            .Where(r => r.RequestType == "Create" && r.Status == "Pending" && r.EventCode.StartsWith("EV"))
            .Select(r => r.EventCode)
            .ToListAsync();

        int maxNumber = 0;
        foreach (var code in eventCodes.Concat(pendingCodes))
        {
            if (int.TryParse(code.Substring(2), out int num) && num > maxNumber)
            {
                maxNumber = num;
            }
        }

        return $"EV{(maxNumber + 1):D3}";
    }
}
