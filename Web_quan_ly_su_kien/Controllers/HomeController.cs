using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;
using Web_quan_ly_su_kien.Models;

namespace Web_quan_ly_su_kien.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly Web_quan_ly_su_kienContext _context;

        public HomeController(ILogger<HomeController> logger, Web_quan_ly_su_kienContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                try
                {
                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    ViewBag.TotalEventTypes = await _context.EventType.CountAsync();
                    ViewBag.TotalEvents = await _context.Event.CountAsync();
                    ViewBag.TotalFollowed = string.IsNullOrEmpty(userId)
                        ? 0
                        : await _context.FollowedEvent.CountAsync(f => f.UserId == userId);

                    if (User.IsInRole("Admin"))
                    {
                        ViewBag.PendingRequests = await _context.EventRequest.CountAsync(r => r.Status == "Pending");
                        ViewBag.UserAddedEvents = await _context.Event.CountAsync(e => e.IsCreatedByUser);
                    }
                    else
                    {
                        ViewBag.MyPendingRequests = string.IsNullOrEmpty(userId)
                            ? 0
                            : await _context.EventRequest.CountAsync(r => r.RequestedByUserId == userId && r.Status == "Pending");
                    }

                    ViewBag.UpcomingEvents = await _context.Event
                        .Include(e => e.EventType)
                        .OrderBy(e => e.EventDate)
                        .Take(4)
                        .ToListAsync();
                }
                catch
                {
                    ViewBag.TotalEventTypes = 0;
                    ViewBag.TotalEvents = 0;
                    ViewBag.TotalFollowed = 0;
                    ViewBag.PendingRequests = 0;
                    ViewBag.UserAddedEvents = 0;
                    ViewBag.MyPendingRequests = 0;
                    ViewBag.UpcomingEvents = new List<Event>();
                }
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
