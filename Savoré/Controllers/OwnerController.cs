using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Savoré.Data;
using Savoré.Models;

namespace Savoré.Controllers
{
    public class OwnerController : Controller
    {
        private readonly AppDbContext _context;

        public OwnerController(AppDbContext context)
        {
            _context = context;
        }

        private bool IsOwner()
        {
            var nama = HttpContext.Session.GetString("UserNama");
            var role = HttpContext.Session.GetString("UserRole");
            return !string.IsNullOrEmpty(nama) && role == "Owner";
        }

        public IActionResult Index()
        {
            if (!IsOwner()) return RedirectToAction("Index", "Home");

            var now = DateTime.Now;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);
            var startOfLastMonth = startOfMonth.AddMonths(-1);
            var start30 = now.AddDays(-29).Date;

            // Orders bulan ini
            var ordersThisMonth = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.Status == "Lunas" && o.CreatedAt >= startOfMonth)
                .AsNoTracking()
                .ToList();

            // Orders bulan lalu
            var ordersLastMonth = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.Status == "Lunas" && o.CreatedAt >= startOfLastMonth && o.CreatedAt < startOfMonth)
                .AsNoTracking()
                .ToList();

            // Revenue harian 30 hari terakhir
            var ordersLast30 = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.Status == "Lunas" && o.CreatedAt >= start30)
                .AsNoTracking()
                .ToList();

            var dailyRevenue = ordersLast30
                .GroupBy(o => o.CreatedAt.Date)
                .Select(g => new {
                    date = g.Key.ToString("dd/MM"),
                    total = g.Sum(o => o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan))
                })
                .OrderBy(x => x.date)
                .ToList();

            // Menu terlaris
            var topMenus = _context.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Menu)
                .Where(o => o.Status == "Lunas" && o.CreatedAt >= startOfMonth)
                .AsNoTracking()
                .SelectMany(o => o.OrderItems)
                .GroupBy(oi => oi.Menu.Nama)
                .Select(g => new { nama = g.Key, qty = g.Sum(oi => oi.Jumlah) })
                .OrderByDescending(x => x.qty)
                .Take(5)
                .ToList();

            var revenueThisMonth = ordersThisMonth.Sum(o => o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan));
            var revenueLastMonth = ordersLastMonth.Sum(o => o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan));
            var growth = revenueLastMonth > 0
                ? Math.Round((double)(revenueThisMonth - revenueLastMonth) / (double)revenueLastMonth * 100, 1)
                : 0;

            ViewBag.OwnerNama = HttpContext.Session.GetString("UserNama");
            ViewBag.RevenueThisMonth = revenueThisMonth;
            ViewBag.RevenueLastMonth = revenueLastMonth;
            ViewBag.Growth = growth;
            ViewBag.TotalOrdersMonth = ordersThisMonth.Count;
            ViewBag.TotalOrdersToday = ordersLast30.Count(o => o.CreatedAt.Date == now.Date);
            ViewBag.RevenueToday = ordersLast30
                .Where(o => o.CreatedAt.Date == now.Date)
                .Sum(o => o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan));
            ViewBag.DailyRevenue = System.Text.Json.JsonSerializer.Serialize(dailyRevenue);
            ViewBag.TopMenus = System.Text.Json.JsonSerializer.Serialize(topMenus);

            return View("~/Views/Dashboard/OwnerDashboard.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}