using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web_quan_ly_su_kien.Models;

[Authorize]
public class EventTypeController : Controller
{
    private readonly Web_quan_ly_su_kienContext _context;

    public EventTypeController(Web_quan_ly_su_kienContext context)
    {
        _context = context;
    }

    // GET: EventType
    public async Task<IActionResult> Index(string search, string sapxep, int pageNumber = 1)
    {
        var eventTypeList = _context.EventType.Include(et => et.Events).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            eventTypeList = eventTypeList.Where(et =>
                et.Code.Contains(search) ||
                et.Name.Contains(search));
        }
        ViewBag.Search = search;

        switch (sapxep)
        {
            case "code_asc":
                eventTypeList = eventTypeList.OrderBy(et => et.Code);
                break;
            case "code_desc":
                eventTypeList = eventTypeList.OrderByDescending(et => et.Code);
                break;
            case "name_asc":
                eventTypeList = eventTypeList.OrderBy(et => et.Name);
                break;
            case "name_desc":
                eventTypeList = eventTypeList.OrderByDescending(et => et.Name);
                break;
            default:
                eventTypeList = eventTypeList.OrderBy(et => et.Code);
                break;
        }
        ViewBag.SortOrder = sapxep;

        int pageSize = 4;
        int tong_sp = await eventTypeList.CountAsync();
        int tong_so_trang = (int)Math.Ceiling((double)tong_sp / pageSize);
        if (pageNumber < 1) pageNumber = 1;
        if (tong_so_trang > 0 && pageNumber > tong_so_trang) pageNumber = tong_so_trang;
        int start = (pageNumber - 1) * pageSize;

        var result = await eventTypeList.Skip(start).Take(pageSize).ToListAsync();

        ViewBag.CurrentPage = pageNumber;
        ViewBag.TotalPages = tong_so_trang;
        ViewBag.TotalItems = tong_sp;

        return View(result);
    }

    // GET: EventType/Details/TEV001
    public async Task<IActionResult> Details(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var eventType = await _context.EventType
            .Include(et => et.Events)
            .FirstOrDefaultAsync(m => m.Code == id);
        if (eventType == null)
        {
            return NotFound();
        }

        return View(eventType);
    }

    // GET: EventType/Create (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var suggestedCode = await GenerateNextEventTypeCodeAsync();
        return View(new EventType { Code = suggestedCode });
    }

    // POST: EventType/Create (Chỉ Admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([Bind("Code,Name")] EventType eventType)
    {
        eventType.Code = (eventType.Code ?? string.Empty).Trim().ToUpper();

        if (await _context.EventType.AnyAsync(e => e.Code == eventType.Code))
        {
            ModelState.AddModelError(nameof(eventType.Code), "Mã loại sự kiện này đã tồn tại.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(eventType);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Thêm loại sự kiện {eventType.Code} thành công.";
            return RedirectToAction(nameof(Index));
        }
        return View(eventType);
    }

    // GET: EventType/Edit/TEV001 (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var eventType = await _context.EventType.FindAsync(id);
        if (eventType == null)
        {
            return NotFound();
        }
        return View(eventType);
    }

    // POST: EventType/Edit/TEV001 (Chỉ Admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(string? id, [Bind("Code,Name")] EventType eventType)
    {
        if (id != eventType.Code)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(eventType);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Cập nhật loại sự kiện {eventType.Code} thành công.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EventTypeExists(eventType.Code))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(eventType);
    }

    // GET: EventType/Delete/TEV001 (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return NotFound();
        }

        var eventType = await _context.EventType
            .Include(et => et.Events)
            .FirstOrDefaultAsync(m => m.Code == id);
        if (eventType == null)
        {
            return NotFound();
        }

        return View(eventType);
    }

    // POST: EventType/Delete/TEV001 (Chỉ Admin)
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConfirmed(string? id)
    {
        var eventType = await _context.EventType.FindAsync(id);
        if (eventType != null)
        {
            _context.EventType.Remove(eventType);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Xóa loại sự kiện {eventType.Code} thành công.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool EventTypeExists(string id)
    {
        return _context.EventType.Any(e => e.Code == id);
    }

    private async Task<string> GenerateNextEventTypeCodeAsync()
    {
        var codes = await _context.EventType
            .Where(t => t.Code.StartsWith("TEV"))
            .Select(t => t.Code)
            .ToListAsync();

        int maxNumber = 0;
        foreach (var code in codes)
        {
            if (int.TryParse(code.Substring(3), out int num) && num > maxNumber)
            {
                maxNumber = num;
            }
        }

        return $"TEV{(maxNumber + 1):D3}";
    }
}
