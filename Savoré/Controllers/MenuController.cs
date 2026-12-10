using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Savoré.Data;

namespace Savoré.Controllers
{
    public class MenuController : Controller
    {
        private readonly AppDbContext _context;

        public MenuController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var guestNama = HttpContext.Session.GetString("GuestNama");
            var guestTable = HttpContext.Session.GetString("GuestTable");
            var memberNama = HttpContext.Session.GetString("MemberNama");
            var isMember = HttpContext.Session.GetString("UserRole") == "Member";

            // Belum pilih meja → balik ke home
            var sudah = !string.IsNullOrEmpty(guestNama) && !string.IsNullOrEmpty(guestTable);
            if (!sudah) return RedirectToAction("Index", "Home");

            var menus = _context.Menus
                .Where(m => m.IsAvailable)
                .OrderBy(m => m.Kategori)
                .AsNoTracking()
                .ToList();

            var totalBeli = int.TryParse(HttpContext.Session.GetString("MemberTotalPembelian"), out var tb) ? tb : 0;
            var memberDiskon = int.TryParse(HttpContext.Session.GetString("MemberDiskon"), out var md) ? md : 0;

            ViewBag.GuestNama = guestNama;
            ViewBag.GuestTable = guestTable;
            ViewBag.IsMember = isMember;
            ViewBag.MemberNama = memberNama ?? "";
            ViewBag.MemberDiskon = memberDiskon.ToString();
            ViewBag.MemberTotalPembelian = totalBeli;

            return View(menus);
        }
    }
}