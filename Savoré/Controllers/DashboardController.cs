using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Savoré.Data;
using Savoré.Models;

public class DashboardController : Controller
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var nama = HttpContext.Session.GetString("UserNama");
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(nama) || string.IsNullOrEmpty(role))
            return RedirectToAction("Index", "Home");

        var currentUser = _context.Users.AsNoTracking().FirstOrDefault(x => x.Nama == nama);
        if (currentUser == null || !currentUser.IsActive)
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        switch (currentUser.Role)
        {
            case "Admin":
                var users = _context.Users.AsNoTracking().Where(u => u.Role != "Admin").ToList();
                ViewBag.CurrentNama = currentUser.Nama;
                ViewBag.Ingredients = _context.Ingredients.OrderBy(i => i.Nama).ToList();
                return View("AdminDashboard", users);

            case "Owner":
                return RedirectToAction("Index", "Owner");

            case "Kasir":
                return RedirectToAction("Index", "Kasir");

            case "Supervisor":
                return RedirectToAction("Index", "Supervisor");

            case "Chef":
                return RedirectToAction("Index", "Chef");

            default:
                HttpContext.Session.Clear();
                return RedirectToAction("Index");
        }
    }

    // semua method lainnya tetap sama persis
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleUser(int id)
    {
        var nama = HttpContext.Session.GetString("UserNama");
        if (string.IsNullOrEmpty(nama)) return RedirectToAction("Index", "Home");
        var currentUser = _context.Users.FirstOrDefault(x => x.Nama == nama);
        if (currentUser == null || currentUser.Role != "Admin") return RedirectToAction("Index");
        var user = _context.Users.Find(id);
        if (user == null || user.Role == "Admin") return RedirectToAction("Index");
        user.IsActive = !user.IsActive;
        _context.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateUser(string Nama, string Password, string Role)
    {
        var currentNama = HttpContext.Session.GetString("UserNama");
        if (string.IsNullOrEmpty(currentNama)) return RedirectToAction("Index", "Home");
        var currentUser = _context.Users.FirstOrDefault(x => x.Nama == currentNama);
        if (currentUser == null || currentUser.Role != "Admin") return RedirectToAction("Index");
        if (string.IsNullOrWhiteSpace(Nama) || string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(Role))
        { TempData["Message"] = "Semua field wajib diisi!"; return RedirectToAction("Index"); }
        if (_context.Users.Any(u => u.Nama == Nama))
        { TempData["Message"] = "Nama sudah terdaftar!"; return RedirectToAction("Index"); }
        if (Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        { TempData["Message"] = "Tidak bisa membuat user dengan role Admin!"; return RedirectToAction("Index"); }
        var user = new Users { Nama = Nama, Role = Role, IsActive = true, CreatedAt = DateTime.Now };
        user.Password = new PasswordHasher<Users>().HashPassword(user, Password);
        _context.Users.Add(user);
        _context.SaveChanges();
        TempData["Message"] = $"User {Nama} ({Role}) berhasil dibuat!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ResetPassword(int id, string newPassword)
    {
        var currentNama = HttpContext.Session.GetString("UserNama");
        if (string.IsNullOrEmpty(currentNama)) return RedirectToAction("Index", "Home");
        var currentUser = _context.Users.FirstOrDefault(x => x.Nama == currentNama);
        if (currentUser == null || currentUser.Role != "Admin") return RedirectToAction("Index");
        if (string.IsNullOrWhiteSpace(newPassword))
        { TempData["Message"] = "Password tidak boleh kosong!"; return RedirectToAction("Index"); }
        var user = _context.Users.Find(id);
        if (user == null || user.Role == "Admin") return RedirectToAction("Index");
        user.Password = new PasswordHasher<Users>().HashPassword(user, newPassword);
        _context.SaveChanges();
        TempData["Message"] = $"Password user {user.Nama} berhasil direset!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditUser(int id, string Nama, string Role, string NewPassword)
    {
        var currentNama = HttpContext.Session.GetString("UserNama");
        if (string.IsNullOrEmpty(currentNama)) return RedirectToAction("Index", "Home");
        var currentUser = _context.Users.FirstOrDefault(x => x.Nama == currentNama);
        if (currentUser == null || currentUser.Role != "Admin") return RedirectToAction("Index");
        var user = _context.Users.Find(id);
        if (user == null || user.Role == "Admin") return RedirectToAction("Index");
        if (string.IsNullOrWhiteSpace(Nama) || string.IsNullOrWhiteSpace(Role))
        { TempData["Message"] = "Nama dan Role wajib diisi!"; return RedirectToAction("Index"); }
        if (Role.Equals("Admin", StringComparison.OrdinalIgnoreCase)) return RedirectToAction("Index");
        user.Nama = Nama; user.Role = Role;
        if (!string.IsNullOrWhiteSpace(NewPassword))
            user.Password = new PasswordHasher<Users>().HashPassword(user, NewPassword);
        _context.SaveChanges();
        TempData["Message"] = $"User {user.Nama} berhasil diperbarui!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteUser(int id)
    {
        var currentNama = HttpContext.Session.GetString("UserNama");
        if (string.IsNullOrEmpty(currentNama)) return RedirectToAction("Index", "Home");
        var currentUser = _context.Users.FirstOrDefault(x => x.Nama == currentNama);
        if (currentUser == null || currentUser.Role != "Admin") return RedirectToAction("Index");
        var user = _context.Users.Find(id);
        if (user == null || user.Role == "Admin" || user.Nama == currentUser.Nama) return RedirectToAction("Index");
        _context.Users.Remove(user);
        _context.SaveChanges();
        TempData["Message"] = $"User {user.Nama} berhasil dihapus!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }
}