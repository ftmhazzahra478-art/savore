using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Savoré.Data;
using Savoré.Models;

public class AuthController : Controller
{
    private readonly AppDbContext _context;

    public AuthController(AppDbContext context)
    {
        _context = context;
    }

    // =========================
    // REGISTER (MEMBER)
    // =========================
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Register(Users model)
    {
        var existingUser = _context.Users
            .FirstOrDefault(x => x.Nama == model.Nama);

        if (existingUser != null)
        {
            TempData["RegisterError"] = "Nama sudah terdaftar!";
            return RedirectToAction("Index", "Home");
        }

        var hasher = new PasswordHasher<Users>();

        var user = new Users
        {
            Nama = model.Nama,
            Role = "Member",
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        user.Password = hasher.HashPassword(user, model.Password);

        try
        {
            _context.Users.Add(user);
            _context.SaveChanges();
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.InnerException?.InnerException?.Message ?? ex.Message;
            return View();
        }

        TempData["RegisterSuccess"] = "Registrasi berhasil! Silakan login.";
        return RedirectToAction("Index", "Home");
    }

    // =========================
    // LOGIN (ADMIN & MEMBER)
    // =========================
    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Login(string nama, string password)
    {
        var user = _context.Users.FirstOrDefault(x => x.Nama == nama);

        if (user == null)
        {
            TempData["LoginError"] = "Nama atau password salah!";
            return RedirectToAction("Index", "Home");
        }

        if (!user.IsActive)
        {
            TempData["LoginError"] = "Akun kamu dinonaktifkan oleh admin!";
            return RedirectToAction("Index", "Home");
        }

        var hasher = new PasswordHasher<Users>();
        var result = hasher.VerifyHashedPassword(user, user.Password, password);

        if (result == PasswordVerificationResult.Failed)
        {
            TempData["LoginError"] = "Nama atau password salah!";
            return RedirectToAction("Index", "Home");
        }

        // 🔥 Update Last Login
        user.LastLoginAt = DateTime.Now;
        _context.SaveChanges();

        // 🔥 Set Session
        HttpContext.Session.SetString("UserNama", user.Nama);
        HttpContext.Session.SetString("UserRole", user.Role);

        if (user.Role == "Member")
        {
            HttpContext.Session.SetString("MemberNama", user.Nama);

            // Hitung total pembelian untuk logika diskon
            var totalBeli = _context.Orders
                .Count(o => o.MemberNama == user.Nama);
            HttpContext.Session.SetString("MemberTotalPembelian", totalBeli.ToString());

            // Diskon aktif setiap kelipatan 3
            // GANTI jadi ini
            var diskon = (totalBeli == 0 || totalBeli % 3 == 0) ? 15 : 0;
            HttpContext.Session.SetString("MemberDiskon", diskon.ToString());

            return RedirectToAction("Index", "Home");
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        var tableNumberStr = HttpContext.Session.GetString("GuestTable");
        if (!string.IsNullOrEmpty(tableNumberStr) && int.TryParse(tableNumberStr, out var tableNumber))
        {
            var table = _context.Tables.FirstOrDefault(t => t.Number == tableNumber);
            if (table != null)
            {
                table.IsOccupied = false;
                table.OccupiedAt = null;
                table.OccupiedBy = null;
                _context.SaveChanges();
            }
        }

        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }
}
