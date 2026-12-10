using Savoré.Data;
using Savoré.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Savoré.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;

        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PilihMeja(string Nama, int tableNumber)
        {
            if (string.IsNullOrWhiteSpace(Nama))
            {
                TempData["GuestError"] = "Nama tidak boleh kosong!";
                return RedirectToAction("Index", "Home");
            }

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var table = _context.Tables
                    .FirstOrDefault(t => t.Number == tableNumber);

                if (table == null)
                {
                    TempData["GuestError"] = $"Meja {tableNumber} tidak ditemukan!";
                    return RedirectToAction("Index", "Home");
                }

                if (table.IsOccupied)
                {
                    TempData["GuestError"] = $"Meja {tableNumber} sudah dipakai orang lain!";
                    return RedirectToAction("Index", "Home");
                }

                var adaOrderAktif = _context.Orders.Any(o =>
                    o.TableNumber == tableNumber &&
                    (o.Status == "Pending" || o.Status == "Diproses"));

                if (adaOrderAktif)
                {
                    table.IsOccupied = true;
                    _context.SaveChanges();
                    transaction.Commit();

                    TempData["GuestError"] = $"Meja {tableNumber} sedang ada pesanan aktif!";
                    return RedirectToAction("Index", "Home");
                }

                table.IsOccupied = true;
                table.OccupiedAt = DateTime.Now;
                table.OccupiedBy = Nama;

                _context.SaveChanges();
                transaction.Commit();

                var memberNama = HttpContext.Session.GetString("MemberNama");
                var namaFinal = !string.IsNullOrEmpty(memberNama) ? memberNama : Nama;

                HttpContext.Session.SetString("GuestNama", namaFinal);
                HttpContext.Session.SetString("GuestTable", tableNumber.ToString());

                return RedirectToAction("Index", "Menu");
            }
            catch (Exception)
            {
                transaction.Rollback();
                TempData["GuestError"] = "Terjadi kesalahan saat memilih meja. Silakan coba lagi.";
                return RedirectToAction("Index", "Home");
            }
        }

        // =========================
        // TAMBAH KE KERANJANG (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TambahKeranjang(int menuId, int jumlah = 1)
        {
            var tableNumber = HttpContext.Session.GetString("GuestTable");
            if (string.IsNullOrEmpty(tableNumber))
                return Json(new { ok = false, msg = "Login dulu!" });

            var cart = GetCart();
            if (cart.ContainsKey(menuId)) cart[menuId] += jumlah;
            else cart[menuId] = jumlah;
            SaveCart(cart);

            return Json(new { ok = true, count = cart.Values.Sum() });
        }

        // =========================
        // KURANGI DARI KERANJANG (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KurangiKeranjang(int menuId)
        {
            var cart = GetCart();
            if (cart.ContainsKey(menuId))
            {
                cart[menuId]--;
                if (cart[menuId] <= 0) cart.Remove(menuId);
            }
            SaveCart(cart);
            return Json(new { ok = true, count = cart.Values.Sum() });
        }

        // =========================
        // HAPUS DARI KERANJANG (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HapusDariKeranjang(int menuId)
        {
            var cart = GetCart();
            cart.Remove(menuId);
            SaveCart(cart);
            return Json(new { ok = true, count = cart.Values.Sum() });
        }

        // =========================
        // GET KERANJANG DATA (AJAX)
        // =========================
        [HttpGet]
        public IActionResult GetKeranjang()
        {
            var cart = GetCart();
            if (!cart.Any())
                return Json(new { items = new object[] { }, total = 0, count = 0 });

            var menuIds = cart.Keys.ToList();
            var menus = _context.Menus.Where(m => menuIds.Contains(m.Id)).AsNoTracking().ToList();

            var memberDiskon = int.TryParse(HttpContext.Session.GetString("MemberDiskon"), out var md) ? md : 0;

            var items = menus.Select(m => {
                var harga = memberDiskon > 0
                    ? Math.Round(m.Harga * (100 - memberDiskon) / 100m, 0)
                    : m.Harga;
                return new
                {
                    id = m.Id,
                    nama = m.Nama,
                    foto = m.FotoPath,
                    harga,
                    jumlah = cart[m.Id],
                    subtotal = harga * cart[m.Id]
                };
            }).ToList();

            return Json(new
            {
                items,
                total = items.Sum(i => i.subtotal),
                count = cart.Values.Sum()
            });
        }

        // =========================
        // CHECKOUT (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout()
        {
            var namaGuest = HttpContext.Session.GetString("GuestNama");
            var tableNumberStr = HttpContext.Session.GetString("GuestTable");

            if (string.IsNullOrEmpty(namaGuest) || string.IsNullOrEmpty(tableNumberStr))
                return Json(new { ok = false, msg = "Session habis, login ulang." });

            var cart = GetCart();
            if (!cart.Any())
                return Json(new { ok = false, msg = "Keranjang kosong!" });

            var tableNumber = int.Parse(tableNumberStr);
            var menuIds = cart.Keys.ToList();
            var menus = _context.Menus.Where(m => menuIds.Contains(m.Id)).ToList();

            var memberNama = HttpContext.Session.GetString("MemberNama");
            var memberDiskon = int.TryParse(HttpContext.Session.GetString("MemberDiskon"), out var md) ? md : 0;

            var order = new Order
            {
                NamaGuest = namaGuest,
                TableNumber = tableNumber,
                Status = "Pending",
                CreatedAt = DateTime.Now,
                MemberNama = memberNama,
                DiskonPersen = memberDiskon,
                OrderItems = menus.Select(m => new OrderItem
                {
                    MenuId = m.Id,
                    Jumlah = cart[m.Id],
                    HargaSatuan = memberDiskon > 0
                        ? Math.Round(m.Harga * (100 - memberDiskon) / 100m, 0)
                        : m.Harga
                }).ToList()
            };

            _context.Orders.Add(order);
            _context.SaveChanges();
            HttpContext.Session.Remove("GuestCart");

            var saved = _context.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Menu)
                .First(o => o.Id == order.Id);

            var orderItems = saved.OrderItems.Select(oi => new {
                nama = oi.Menu?.Nama,
                jumlah = oi.Jumlah,
                subtotal = oi.HargaSatuan * oi.Jumlah
            }).ToList();

            return Json(new
            {
                ok = true,
                orderId = order.Id,
                namaGuest = order.NamaGuest,
                meja = order.TableNumber,
                total = orderItems.Sum(i => i.subtotal),
                waktu = order.CreatedAt.ToString("dd MMM yyyy, HH:mm"),
                items = orderItems
            });
        }

        // =========================
        // SELESAI / KELUAR MEJA
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SelesaiMeja()
        {
            var tableNumberStr = HttpContext.Session.GetString("GuestTable");
            if (!string.IsNullOrEmpty(tableNumberStr))
            {
                var tableNumber = int.Parse(tableNumberStr);

                var table = _context.Tables.FirstOrDefault(t => t.Number == tableNumber);
                if (table != null)
                {
                    table.IsOccupied = false;
                    table.OccupiedAt = null;
                    table.OccupiedBy = null;
                    _context.SaveChanges();
                }
            }

            HttpContext.Session.Remove("GuestNama");
            HttpContext.Session.Remove("GuestTable");
            HttpContext.Session.Remove("GuestCart");
            HttpContext.Session.Remove("MemberNama");
            HttpContext.Session.Remove("MemberDiskon");
            HttpContext.Session.Remove("MemberTotalPembelian");

            return RedirectToAction("Index", "Home");
        }

        // =========================
        // TAKE AWAY — Buka Halaman
        // =========================
        [HttpGet]
        public IActionResult TakeAway(string? filterKategori, string? searchQuery)
        {
            var menus = _context.Menus
                .Where(m => m.IsAvailable)
                .AsNoTracking()
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filterKategori) && filterKategori != "Semua")
                menus = menus.Where(m => m.Kategori == filterKategori);

            if (!string.IsNullOrWhiteSpace(searchQuery))
                menus = menus.Where(m => m.Nama.Contains(searchQuery, StringComparison.OrdinalIgnoreCase));

            ViewBag.FilterKategori = filterKategori ?? "Semua";
            ViewBag.SearchQuery = searchQuery ?? "";
            ViewBag.Kategori = _context.Menus
                .Where(m => m.IsAvailable)
                .Select(m => m.Kategori)
                .Distinct()
                .OrderBy(k => k)
                .ToList();

            var cart = GetTakeAwayCart();
            var menuIds = cart.Keys.ToList();
            var cartMenus = _context.Menus
                .Where(m => menuIds.Contains(m.Id))
                .AsNoTracking()
                .ToList();

            var memberDiskon = int.TryParse(HttpContext.Session.GetString("MemberDiskon"), out var md) ? md : 0;

            ViewBag.KeranjangItems = cartMenus.Select(m => new
            {
                Id = m.Id,
                Nama = m.Nama,
                Foto = m.FotoPath,
                Harga = memberDiskon > 0
                               ? Math.Round(m.Harga * (100 - memberDiskon) / 100m, 0)
                               : m.Harga,
                Jumlah = cart[m.Id],
                Subtotal = (memberDiskon > 0
                               ? Math.Round(m.Harga * (100 - memberDiskon) / 100m, 0)
                               : m.Harga) * cart[m.Id]
            }).ToList<dynamic>();

            ViewBag.TotalHarga = (ViewBag.KeranjangItems as List<dynamic>)
                ?.Sum((dynamic i) => (decimal)i.Subtotal) ?? 0m;

            return View(menus.ToList());
        }

        // =========================
        // TAKE AWAY — Tambah (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TambahTakeAway(int menuId, int jumlah = 1)
        {
            var cart = GetTakeAwayCart();
            if (cart.ContainsKey(menuId)) cart[menuId] += jumlah;
            else cart[menuId] = jumlah;
            SaveTakeAwayCart(cart);

            return Json(new { ok = true, count = cart.Values.Sum() });
        }

        // =========================
        // TAKE AWAY — Kurangi (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KurangiTakeAway(int menuId)
        {
            var cart = GetTakeAwayCart();
            if (cart.ContainsKey(menuId))
            {
                cart[menuId]--;
                if (cart[menuId] <= 0) cart.Remove(menuId);
            }
            SaveTakeAwayCart(cart);
            return Json(new { ok = true, count = cart.Values.Sum() });
        }

        // =========================
        // TAKE AWAY — Hapus (AJAX)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HapusTakeAway(int menuId)
        {
            var cart = GetTakeAwayCart();
            cart.Remove(menuId);
            SaveTakeAwayCart(cart);
            return Json(new { ok = true, count = cart.Values.Sum() });
        }

        // =========================
        // TAKE AWAY — Get Keranjang (AJAX)
        // =========================
        [HttpGet]
        public IActionResult GetKeranjangTakeAway()
        {
            var cart = GetTakeAwayCart();
            if (!cart.Any())
                return Json(new { items = new object[] { }, total = 0, count = 0 });

            var menuIds = cart.Keys.ToList();
            var menus = _context.Menus.Where(m => menuIds.Contains(m.Id)).AsNoTracking().ToList();
            var memberDiskon = int.TryParse(HttpContext.Session.GetString("MemberDiskon"), out var md) ? md : 0;

            var items = menus.Select(m => {
                var harga = memberDiskon > 0
                    ? Math.Round(m.Harga * (100 - memberDiskon) / 100m, 0)
                    : m.Harga;
                return new
                {
                    id = m.Id,
                    nama = m.Nama,
                    foto = m.FotoPath,
                    harga,
                    jumlah = cart[m.Id],
                    subtotal = harga * cart[m.Id]
                };
            }).ToList();

            return Json(new
            {
                items,
                total = items.Sum(i => i.subtotal),
                count = cart.Values.Sum()
            });
        }

        // =========================
        // TAKE AWAY — Checkout
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CheckoutTakeAway(string namaCustomer)
        {
            if (string.IsNullOrWhiteSpace(namaCustomer))
                return Json(new { ok = false, msg = "Nama customer tidak boleh kosong!" });

            var cart = GetTakeAwayCart();
            if (!cart.Any())
                return Json(new { ok = false, msg = "Keranjang kosong!" });

            var menuIds = cart.Keys.ToList();
            var menus = _context.Menus.Where(m => menuIds.Contains(m.Id)).ToList();

            var memberNama = HttpContext.Session.GetString("MemberNama");
            var memberDiskon = int.TryParse(HttpContext.Session.GetString("MemberDiskon"), out var md) ? md : 0;

            var hariIni = DateTime.Today;
            var nomorAntrian = (_context.Orders
                .Where(o => o.IsTakeAway && o.CreatedAt >= hariIni)
                .Max(o => (int?)o.NomorAntrian) ?? 0) + 1;

            var order = new Order
            {
                NamaGuest = namaCustomer,
                TableNumber = 0,
                Status = "Pending",
                CreatedAt = DateTime.Now,
                IsTakeAway = true,
                NomorAntrian = nomorAntrian,
                MemberNama = memberNama,
                DiskonPersen = memberDiskon,
                OrderItems = menus.Select(m => new OrderItem
                {
                    MenuId = m.Id,
                    Jumlah = cart[m.Id],
                    HargaSatuan = memberDiskon > 0
                        ? Math.Round(m.Harga * (100 - memberDiskon) / 100m, 0)
                        : m.Harga
                }).ToList()
            };

            _context.Orders.Add(order);
            _context.SaveChanges();
            HttpContext.Session.Remove("TakeAwayCart");

            var saved = _context.Orders
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Menu)
                .First(o => o.Id == order.Id);

            var orderItems = saved.OrderItems.Select(oi => new {
                nama = oi.Menu?.Nama,
                jumlah = oi.Jumlah,
                subtotal = oi.HargaSatuan * oi.Jumlah
            }).ToList();

            return Json(new
            {
                ok = true,
                orderId = order.Id,
                namaGuest = order.NamaGuest,
                nomorAntrian = order.NomorAntrian,
                total = orderItems.Sum(i => i.subtotal),
                waktu = order.CreatedAt.ToString("dd MMM yyyy, HH:mm"),
                items = orderItems
            });
        }

        // =========================
        // HELPER — Keranjang Meja
        // =========================
        private Dictionary<int, int> GetCart()
        {
            var cartStr = HttpContext.Session.GetString("GuestCart");
            if (string.IsNullOrEmpty(cartStr)) return new Dictionary<int, int>();
            return cartStr.Split(',')
                .Select(x => x.Split(':'))
                .Where(x => x.Length == 2)
                .ToDictionary(x => int.Parse(x[0]), x => int.Parse(x[1]));
        }

        private void SaveCart(Dictionary<int, int> cart)
        {
            HttpContext.Session.SetString("GuestCart",
                string.Join(",", cart.Select(x => $"{x.Key}:{x.Value}")));
        }

        // =========================
        // HELPER — Keranjang Take Away
        // =========================
        private Dictionary<int, int> GetTakeAwayCart()
        {
            var cartStr = HttpContext.Session.GetString("TakeAwayCart");
            if (string.IsNullOrEmpty(cartStr)) return new Dictionary<int, int>();
            return cartStr.Split(',')
                .Select(x => x.Split(':'))
                .Where(x => x.Length == 2)
                .ToDictionary(x => int.Parse(x[0]), x => int.Parse(x[1]));
        }

        private void SaveTakeAwayCart(Dictionary<int, int> cart)
        {
            HttpContext.Session.SetString("TakeAwayCart",
                string.Join(",", cart.Select(x => $"{x.Key}:{x.Value}")));
        }
    }
}
