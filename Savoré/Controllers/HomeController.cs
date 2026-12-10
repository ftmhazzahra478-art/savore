using Microsoft.AspNetCore.Mvc;
using Savoré.Data;
using Savoré.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Threading.Tasks;

namespace cafery.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Session data untuk Guest & Member
            var guestNama = HttpContext.Session.GetString("GuestNama");
            var guestTable = HttpContext.Session.GetString("GuestTable");
            var memberNama = HttpContext.Session.GetString("MemberNama");

            ViewBag.GuestNama = guestNama;
            ViewBag.GuestTable = guestTable;

            var sudahPilihMeja = !string.IsNullOrEmpty(guestNama) && !string.IsNullOrEmpty(guestTable);
            var isMember = !string.IsNullOrEmpty(memberNama);

            ViewBag.IsMember = isMember;
            ViewBag.MemberNama = memberNama ?? "";
            ViewBag.ShowPilihMeja = isMember && !sudahPilihMeja;

            if (isMember)
            {
                var memberDiskon = HttpContext.Session.GetString("MemberDiskon");
                var totalBeli = HttpContext.Session.GetString("MemberTotalPembelian");
                ViewBag.MemberDiskon = memberDiskon ?? "0";
                ViewBag.MemberTotalPembelian = string.IsNullOrEmpty(totalBeli) ? 0 : int.Parse(totalBeli);
            }
            else
            {
                ViewBag.MemberDiskon = "0";
                ViewBag.MemberTotalPembelian = 0;
            }

            // ================== RATING TOKEN & MESSAGE ==================
            if (TempData["RatingToken"] != null)
            {
                ViewBag.RatingToken = TempData["RatingToken"].ToString();
                TempData.Keep("RatingToken");
            }
            if (TempData["Message"] != null)
                ViewBag.Message = TempData["Message"];
            if (TempData["Error"] != null)
                ViewBag.Error = TempData["Error"];

            // ================== RATING SUMMARY ==================
            var ratingSummary = await _context.Reviews
                .Where(r => r.Rating > 0)
                .GroupBy(r => 1)
                .Select(g => new
                {
                    AverageRating = g.Average(r => r.Rating),
                    TotalReviews = g.Count(),
                    FiveStar = g.Count(r => r.Rating == 5),
                    FourStar = g.Count(r => r.Rating == 4),
                    ThreeStar = g.Count(r => r.Rating == 3),
                    TwoStar = g.Count(r => r.Rating == 2),
                    OneStar = g.Count(r => r.Rating == 1)
                })
                .FirstOrDefaultAsync();

            ViewBag.AverageRating = Math.Round(ratingSummary?.AverageRating ?? 0, 1);
            ViewBag.TotalReviews = ratingSummary?.TotalReviews ?? 0;
            ViewBag.FiveStar = ratingSummary?.FiveStar ?? 0;
            ViewBag.FourStar = ratingSummary?.FourStar ?? 0;
            ViewBag.ThreeStar = ratingSummary?.ThreeStar ?? 0;
            ViewBag.TwoStar = ratingSummary?.TwoStar ?? 0;
            ViewBag.OneStar = ratingSummary?.OneStar ?? 0;

            // ================== DATA MEJA ==================
            var allTables = await _context.Tables
                .OrderBy(t => t.Number)
                .AsNoTracking()
                .ToListAsync();

            var availableTables = allTables.Where(t => !t.IsOccupied).ToList();

            ViewBag.AllTables = allTables;           // Semua meja (opsional)
            ViewBag.AvailableTables = availableTables; // Hanya meja kosong

            return View();
        }
        // ================== HALAMAN REVIEWS (View di Folder Rating) ==================
        [Route("Reviews")]
        [Route("Rating/Reviews")]
        public async Task<IActionResult> Reviews(int page = 1)
        {
            int pageSize = 5;

            // Hitung total reviews
            var totalReviewsCount = await _context.Reviews
                .Where(r => r.Rating > 0)
                .CountAsync();

            // Ambil data reviews dengan pagination
            var reviews = await _context.Reviews
                .Where(r => r.Rating > 0)
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Rating Summary + Breakdown
            var ratingSummary = await _context.Reviews
                .Where(r => r.Rating > 0)
                .GroupBy(r => 1)
                .Select(g => new
                {
                    AverageRating = Math.Round(g.Average(r => r.Rating), 1),
                    TotalReviews = g.Count(),
                    FiveStar = g.Count(r => r.Rating == 5),
                    FourStar = g.Count(r => r.Rating == 4),
                    ThreeStar = g.Count(r => r.Rating == 3),
                    TwoStar = g.Count(r => r.Rating == 2),
                    OneStar = g.Count(r => r.Rating == 1)
                })
                .FirstOrDefaultAsync();

            ViewBag.AverageRating = ratingSummary?.AverageRating ?? 0;
            ViewBag.TotalReviews = ratingSummary?.TotalReviews ?? 0;
            ViewBag.FiveStar = ratingSummary?.FiveStar ?? 0;
            ViewBag.FourStar = ratingSummary?.FourStar ?? 0;
            ViewBag.ThreeStar = ratingSummary?.ThreeStar ?? 0;
            ViewBag.TwoStar = ratingSummary?.TwoStar ?? 0;
            ViewBag.OneStar = ratingSummary?.OneStar ?? 0;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalReviewsCount / pageSize);

            // Penting: Specify lokasi view secara eksplisit
            return View("~/Views/Rating/Reviews.cshtml", reviews);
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