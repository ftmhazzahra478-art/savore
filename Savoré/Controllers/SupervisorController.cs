using Savoré.Data;
using Savoré.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Savoré.Models;

namespace Savoré.Controllers
{
    public class SupervisorController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public SupervisorController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // =========================
        // HELPER: Cek session Supervisor
        // =========================
        private Users? GetSupervisor()
        {
            var nama = HttpContext.Session.GetString("UserNama");
            if (string.IsNullOrEmpty(nama)) return null;

            var user = _context.Users.FirstOrDefault(x => x.Nama == nama);
            if (user == null || !user.IsActive) return null;
            if (user.Role != "Supervisor" && user.Role != "Admin") return null;

            return user;
        }

        // =========================
        // DASHBOARD SUPERVISOR
        // =========================
        public IActionResult Index()
        {
            var user = GetSupervisor();
            if (user == null) return RedirectToAction("Index", "Home");

            ViewBag.CurrentNama = user.Nama;
            ViewBag.CurrentRole = user.Role;

            var viewModel = new SupervisorViewModel
            {
                Menus = _context.Menus
                    .Include(m => m.MenuIngredients)
                    .ThenInclude(mi => mi.Ingredient)
                    .AsNoTracking()
                    .OrderBy(m => m.Kategori).ThenBy(m => m.Nama)
                    .ToList(),

                Ingredients = _context.Ingredients
                    .AsNoTracking()
                    .OrderBy(i => i.Nama)
                    .ToList()
            };

            return View("~/Views/Dashboard/SupervisorDashboard.cshtml", viewModel);
        }

        // =========================
        // MENU - CREATE
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMenu(string Nama, decimal Harga, string Kategori,
                                                    string? Deskripsi, IFormFile? Foto)
        {
            var user = GetSupervisor();
            if (user == null) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(Nama) || string.IsNullOrWhiteSpace(Kategori) || Harga <= 0)
            {
                TempData["Message"] = "Nama, harga, dan kategori wajib diisi!";
                TempData["MessageType"] = "error";
                return RedirectToAction("Index");
            }

            var menu = new Menu
            {
                Nama = Nama,
                Harga = Harga,
                Kategori = Kategori,
                Deskripsi = Deskripsi,
                IsAvailable = true,
                CreatedAt = DateTime.Now
            };

            // Upload foto
            if (Foto != null && Foto.Length > 0)
            {
                var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(Foto.FileName).ToLower();
                if (!allowedExt.Contains(ext))
                {
                    TempData["Message"] = "Format foto harus JPG, PNG, atau WEBP!";
                    TempData["MessageType"] = "error";
                    return RedirectToAction("Index");
                }

                var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "menu");
                Directory.CreateDirectory(uploadDir);

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await Foto.CopyToAsync(stream);

                menu.FotoPath = $"/uploads/menu/{fileName}";
            }

            _context.Menus.Add(menu);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Menu '{Nama}' berhasil ditambahkan!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "menu";
            return RedirectToAction("Index");
        }

        // =========================
        // MENU - EDIT
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditMenu(int id, string Nama, decimal Harga, string Kategori,
                                                  string? Deskripsi, IFormFile? Foto, bool IsAvailable)
        {
            var user = GetSupervisor();
            if (user == null) return RedirectToAction("Index", "Home");

            var menu = await _context.Menus.FindAsync(id);
            if (menu == null) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(Nama) || string.IsNullOrWhiteSpace(Kategori) || Harga <= 0)
            {
                TempData["Message"] = "Nama, harga, dan kategori wajib diisi!";
                TempData["MessageType"] = "error";
                TempData["ActiveTab"] = "menu";
                return RedirectToAction("Index");
            }

            menu.Nama = Nama;
            menu.Harga = Harga;
            menu.Kategori = Kategori;
            menu.Deskripsi = Deskripsi;
            menu.IsAvailable = IsAvailable;

            // Upload foto baru (kalau ada)
            if (Foto != null && Foto.Length > 0)
            {
                var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(Foto.FileName).ToLower();
                if (!allowedExt.Contains(ext))
                {
                    TempData["Message"] = "Format foto harus JPG, PNG, atau WEBP!";
                    TempData["MessageType"] = "error";
                    TempData["ActiveTab"] = "menu";
                    return RedirectToAction("Index");
                }

                // Hapus foto lama
                if (!string.IsNullOrEmpty(menu.FotoPath))
                {
                    var oldPath = Path.Combine(_env.WebRootPath, menu.FotoPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "menu");
                Directory.CreateDirectory(uploadDir);

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadDir, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await Foto.CopyToAsync(stream);

                menu.FotoPath = $"/uploads/menu/{fileName}";
            }

            await _context.SaveChangesAsync();

            TempData["Message"] = $"Menu '{menu.Nama}' berhasil diperbarui!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "menu";
            return RedirectToAction("Index");
        }

        // =========================
        // MENU - DELETE (ADMIN & SUPERVISOR)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMenu(int id)
        {
            var currentUser = GetSupervisor();
            if (currentUser == null) return RedirectToAction("Index", "Home");

            var menu = await _context.Menus.FindAsync(id);
            if (menu == null) return RedirectToAction("Index");

            // Hapus OrderItemIngredients dulu (child of OrderItem)
            var orderItemIds = _context.OrderItems
                .Where(oi => oi.MenuId == id)
                .Select(oi => oi.Id);
            var orderItemIngredients = _context.OrderItemIngredients
                .Where(x => orderItemIds.Contains(x.OrderItemId));
            _context.OrderItemIngredients.RemoveRange(orderItemIngredients);

            // Hapus OrderItems
            var orderItems = _context.OrderItems.Where(oi => oi.MenuId == id);
            _context.OrderItems.RemoveRange(orderItems);

            // Hapus foto
            if (!string.IsNullOrEmpty(menu.FotoPath))
            {
                var filePath = Path.Combine(_env.WebRootPath, menu.FotoPath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }

            _context.Menus.Remove(menu);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Menu '{menu.Nama}' berhasil dihapus!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "menu";
            return RedirectToAction("Index");
        }

        // =========================
        // INGREDIENT - CREATE
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateIngredient(string Nama, string Satuan,
                                                          decimal Stok, decimal StokMinimum)
        {
            var user = GetSupervisor();
            if (user == null) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(Nama) || string.IsNullOrWhiteSpace(Satuan))
            {
                TempData["Message"] = "Nama dan satuan wajib diisi!";
                TempData["MessageType"] = "error";
                TempData["ActiveTab"] = "ingredients";
                return RedirectToAction("Index");
            }

            var existing = await _context.Ingredients.AnyAsync(i => i.Nama == Nama);
            if (existing)
            {
                TempData["Message"] = $"Ingredient '{Nama}' sudah ada!";
                TempData["MessageType"] = "error";
                TempData["ActiveTab"] = "ingredients";
                return RedirectToAction("Index");
            }

            var ingredient = new Ingredient
            {
                Nama = Nama,
                Satuan = Satuan,
                Stok = Stok,
                StokMinimum = StokMinimum,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _context.Ingredients.Add(ingredient);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Ingredient '{Nama}' berhasil ditambahkan!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "ingredients";
            return RedirectToAction("Index");
        }

        // =========================
        // INGREDIENT - EDIT & UPDATE STOK
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditIngredient(int id, string Nama, string Satuan,
                                                        decimal Stok, decimal StokMinimum)
        {
            var user = GetSupervisor();
            if (user == null) return RedirectToAction("Index", "Home");

            var ingredient = await _context.Ingredients.FindAsync(id);
            if (ingredient == null) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(Nama) || string.IsNullOrWhiteSpace(Satuan))
            {
                TempData["Message"] = "Nama dan satuan wajib diisi!";
                TempData["MessageType"] = "error";
                TempData["ActiveTab"] = "ingredients";
                return RedirectToAction("Index");
            }

            ingredient.Nama = Nama;
            ingredient.Satuan = Satuan;
            ingredient.Stok = Stok;
            ingredient.StokMinimum = StokMinimum;
            ingredient.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Message"] = $"Ingredient '{ingredient.Nama}' berhasil diperbarui!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "ingredients";
            return RedirectToAction("Index");
        }

        // =========================
        // INGREDIENT - UPDATE STOK SAJA (quick action)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStok(int id, decimal stokBaru)
        {
            var user = GetSupervisor();
            if (user == null) return RedirectToAction("Index", "Home");

            var ingredient = await _context.Ingredients.FindAsync(id);
            if (ingredient == null) return RedirectToAction("Index");

            if (stokBaru < 0)
            {
                TempData["Message"] = "Stok tidak boleh negatif!";
                TempData["MessageType"] = "error";
                TempData["ActiveTab"] = "ingredients";
                return RedirectToAction("Index");
            }

            ingredient.Stok = stokBaru;
            ingredient.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Message"] = $"Stok '{ingredient.Nama}' diperbarui menjadi {stokBaru} {ingredient.Satuan}!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "ingredients";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteIngredient(int id)
        {
            var currentUser = GetSupervisor();
            if (currentUser == null) return RedirectToAction("Index", "Home");

            var ingredient = await _context.Ingredients.FindAsync(id);
            if (ingredient == null) return RedirectToAction("Index");

            // Hapus relasi di OrderItemIngredients dulu
            var relatedItems = _context.OrderItemIngredients
                .Where(x => x.IngredientId == id);
            _context.OrderItemIngredients.RemoveRange(relatedItems);

            // Hapus relasi di MenuIngredients juga
            var menuIngredients = _context.MenuIngredients
                .Where(x => x.IngredientId == id);
            _context.MenuIngredients.RemoveRange(menuIngredients);

            _context.Ingredients.Remove(ingredient);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Ingredient '{ingredient.Nama}' berhasil dihapus!";
            TempData["MessageType"] = "success";
            TempData["ActiveTab"] = "ingredients";
            return RedirectToAction("Index");
        }
    }

    // =========================
    // VIEWMODEL
    // =========================
    public class SupervisorViewModel
    {
        public List<Menu> Menus { get; set; } = new();
        public List<Ingredient> Ingredients { get; set; } = new();
    }
}