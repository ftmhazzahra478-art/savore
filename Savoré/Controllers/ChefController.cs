using Savoré.Data;
using Savoré.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


namespace Savoré.Controllers
{
    public class ChefController : Controller
    {
        private readonly AppDbContext _context;

        public ChefController(AppDbContext context)
        {
            _context = context;
        }

        private Users? GetChef()
        {
            var nama = HttpContext.Session.GetString("UserNama");
            if (string.IsNullOrEmpty(nama)) return null;
            var user = _context.Users.FirstOrDefault(x => x.Nama == nama);
            if (user == null || !user.IsActive) return null;
            if (user.Role != "Chef" && user.Role != "Admin") return null;
            return user;
        }

        // =========================
        // DASHBOARD CHEF — daftar order masuk
        // =========================
        public IActionResult Index()
        {
            var user = GetChef();
            if (user == null) return RedirectToAction("Index", "Home");

            ViewBag.CurrentNama = user.Nama;

            var orders = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Menu)
                .ThenInclude(m => m.MenuIngredients)
                .ThenInclude(mi => mi.Ingredient)
                .Where(o => o.Status == "Pending" || o.Status == "Diproses")
                .OrderBy(o => o.CreatedAt)
                .AsNoTracking()
                .ToList();

            var allIngredients = _context.Ingredients
                .AsNoTracking()
                .OrderBy(i => i.Nama)
                .ToList();

            ViewBag.AllIngredients = allIngredients;

            return View("~/Views/Dashboard/ChefDashboard.cshtml", orders);
        }

        // =========================
        // AMBIL ORDER — Chef mulai proses
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AmbilOrder(int orderId)
        {
            var user = GetChef();
            if (user == null) return RedirectToAction("Index", "Home");

            var order = _context.Orders.Find(orderId);
            if (order == null || order.Status != "Pending")
                return RedirectToAction("Index");

            order.Status = "Diproses";
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        // =========================
        // KONFIRMASI SELESAI + INPUT INGREDIENTS
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KonfirmasiSelesai(int orderId,
            List<int> ingredientIds, List<decimal> jumlahIngredients)
        {
            var user = GetChef();
            if (user == null) return RedirectToAction("Index", "Home");

            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemIngredients)
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null || order.Status != "Diproses")
                return RedirectToAction("Index");

            // Simpan ingredients yang dipakai & kurangi stok
            if (ingredientIds != null && ingredientIds.Count > 0)
            {
                for (int i = 0; i < ingredientIds.Count; i++)
                {
                    var ingId = ingredientIds[i];
                    var jumlah = (i < jumlahIngredients.Count) ? jumlahIngredients[i] : 0;
                    if (jumlah <= 0) continue;

                    // Simpan ke OrderItemIngredient (di order pertama sebagai referensi)
                    var firstItem = order.OrderItems.FirstOrDefault();
                    if (firstItem != null)
                    {
                        firstItem.OrderItemIngredients.Add(new OrderItemIngredient
                        {
                            IngredientId = ingId,
                            Jumlah = jumlah
                        });
                    }

                    // Kurangi stok ingredient
                    var ingredient = _context.Ingredients.Find(ingId);
                    if (ingredient != null)
                    {
                        ingredient.Stok = Math.Max(0, ingredient.Stok - jumlah);
                        ingredient.UpdatedAt = DateTime.Now;
                    }
                }
            }

            order.Status = order.IsTakeAway ? "Lunas" : "Siap";
            _context.SaveChanges();

            TempData["Message"] = $"Order #{orderId} selesai dimasak!";
            return RedirectToAction("Index");
        }

        // =========================
        // API: ambil default ingredients dari menu (untuk prefill form)
        // =========================
        public IActionResult DefaultIngredients(int orderId)
        {
            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Menu)
                .ThenInclude(m => m.MenuIngredients)
                .ThenInclude(mi => mi.Ingredient)
                .AsNoTracking()
                .FirstOrDefault(o => o.Id == orderId);

            if (order == null) return Json(new List<object>());

            // Kalkulasi total ingredients dari semua menu item × jumlah
            var totalIngredients = order.OrderItems
                .SelectMany(oi => oi.Menu.MenuIngredients.Select(mi => new
                {
                    mi.IngredientId,
                    NamaIngredient = mi.Ingredient.Nama,
                    Satuan = mi.Ingredient.Satuan,
                    TotalJumlah = mi.Jumlah * oi.Jumlah
                }))
                .GroupBy(x => x.IngredientId)
                .Select(g => new
                {
                    IngredientId = g.Key,
                    NamaIngredient = g.First().NamaIngredient,
                    Satuan = g.First().Satuan,
                    TotalJumlah = g.Sum(x => x.TotalJumlah)
                })
                .ToList();

            return Json(totalIngredients);
        }
    }
}