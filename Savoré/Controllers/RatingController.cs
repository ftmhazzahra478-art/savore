using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Savoré.Data;
using Savoré.Models;

namespace Savoré.Controllers
{
    public class RatingController : Controller
    {
        private readonly AppDbContext _context;

        public RatingController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Rating/Index?token=ABC12345
        public IActionResult Index(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "Rating Token tidak boleh kosong.";
                return RedirectToAction("Index", "Home");
            }

            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Menu)
                .FirstOrDefault(o => o.RatingToken == token && o.Status == "Lunas");

            if (order == null)
            {
                TempData["Error"] = "Rating Token tidak valid atau tidak ditemukan.";
                return RedirectToAction("Index", "Home");
            }

            if (order.SudahDirating)
            {
                TempData["Error"] = "Anda sudah memberikan rating untuk pesanan ini.";
                return RedirectToAction("Index", "Home");
            }

            return View(order);   // Kirim data order ke view rating
        }

        // API untuk cek token dari halaman Home (AJAX)
        [HttpGet]
        public IActionResult CekToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length != 8)
                return Json(new { success = false, message = "Token harus 8 karakter" });

            var order = _context.Orders
                .FirstOrDefault(o => o.RatingToken == token && o.Status == "Lunas");

            if (order == null)
                return Json(new { success = false, message = "Token tidak valid atau tidak ditemukan" });

            if (order.SudahDirating)
                return Json(new { success = false, message = "Token ini sudah digunakan untuk rating" });

            return Json(new { success = true });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Simpan(string token, int rating, string? komentar)
        {
            if (string.IsNullOrEmpty(token) || rating < 1 || rating > 5)
            {
                TempData["Error"] = "Data rating tidak valid.";
                return RedirectToAction("Index", "Home");
            }

            var order = _context.Orders
                .FirstOrDefault(o => o.RatingToken == token && o.Status == "Lunas");

            if (order == null || order.SudahDirating)
            {
                TempData["Error"] = "Token tidak valid atau sudah digunakan untuk rating.";
                return RedirectToAction("Index", "Home");
            }

            var review = new Review
            {
                OrderId = order.Id,
                NamaGuest = order.NamaGuest ?? "Guest",
                Rating = Math.Clamp(rating, 1, 5),
                Komentar = komentar?.Trim(),
                CreatedAt = DateTime.Now
            };

            order.SudahDirating = true;

            _context.Reviews.Add(review);
            _context.SaveChanges();

            TempData["Message"] = "Terima kasih atas rating dan ulasannya!";
            return RedirectToAction("TerimaKasih");
        }

        public IActionResult TerimaKasih()
        {
            return View("TerimaKasih");   // Pastikan nama view benar
        }

      
    }
}