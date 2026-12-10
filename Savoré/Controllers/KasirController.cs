using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Savoré.Data;
using Savoré.Models;
using System.Linq;

namespace Savoré.Controllers
{
    public class KasirController : Controller
    {
        private readonly AppDbContext _context;

        public KasirController(AppDbContext context)
        {
            _context = context;
        }

        private Users? GetKasir()
        {
            var nama = HttpContext.Session.GetString("UserNama");
            if (string.IsNullOrEmpty(nama)) return null;
            var user = _context.Users.FirstOrDefault(x => x.Nama == nama);
            if (user == null || !user.IsActive) return null;
            if (user.Role != "Kasir" && user.Role != "Admin") return null;
            return user;
        }

        // =========================
        // DASHBOARD KASIR
        // =========================
        public IActionResult Index()
        {
            var user = GetKasir();
            if (user == null) return RedirectToAction("Index", "Home");

            var existingTables = _context.Tables.ToList();
            for (int i = 1; i <= 20; i++)
            {
                if (!existingTables.Any(t => t.Number == i))
                {
                    _context.Tables.Add(new Table { Number = i, IsOccupied = false });
                }
            }
            _context.SaveChanges();

            var tables = _context.Tables
                .OrderBy(t => t.Number)
                .AsNoTracking()
                .ToList();

            var activeOrders = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Menu)
                .Where(o => o.Status != "Lunas")
                .AsNoTracking()
                .ToList();

            ViewBag.ActiveOrders = activeOrders;
            return View("~/Views/Dashboard/KasirDashboard.cshtml", tables);
        }

        public IActionResult SeedMeja()
        {
            for (int i = 1; i <= 20; i++)
            {
                if (!_context.Tables.Any(t => t.Number == i))
                {
                    _context.Tables.Add(new Table { Number = i, IsOccupied = false });
                }
            }
            _context.SaveChanges();
            return Json(_context.Tables.OrderBy(t => t.Number).ToList());
        }

        // =========================
        // DETAIL MEJA (AJAX)
        // =========================
        public IActionResult DetailMeja(int tableNumber)
        {
            var user = GetKasir();
            if (user == null) return Json(new { error = "Unauthorized" });

            var orders = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Menu)
                .Where(o => o.TableNumber == tableNumber && o.Status != "Lunas")
                .OrderByDescending(o => o.CreatedAt)
                .AsNoTracking()
                .ToList();

            var memberNama = orders.FirstOrDefault(o => !string.IsNullOrEmpty(o.MemberNama))?.MemberNama;
            Users? member = null;
            if (!string.IsNullOrEmpty(memberNama))
            {
                member = _context.Users.AsNoTracking()
                    .FirstOrDefault(u => u.Nama == memberNama && u.Role == "Member");
            }

            return Json(orders.Select(o => new
            {
                id = o.Id,
                namaGuest = o.NamaGuest,
                tableNumber = o.TableNumber,
                status = o.Status,
                createdAt = o.CreatedAt,
                memberNama = member?.Nama,
                diskonAktif = member?.DiskonAktif ?? false,
                // FIX #4: tambah diskonPersen supaya JS bisa baca
                diskonPersen = o.DiskonPersen,
                items = o.OrderItems.Select(oi => new {
                    id = oi.Id,
                    namaMenu = oi.Menu.Nama,
                    jumlah = oi.Jumlah,
                    hargaSatuan = oi.HargaSatuan,
                    subtotal = oi.Jumlah * oi.HargaSatuan
                }),
                total = o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan)
            }));
        }

        // =========================
        // KONFIRMASI PEMBAYARAN
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KonfirmasiPembayaran(
     int tableNumber,
     string metodeBayar,
     decimal uangDiterima = 0,
     bool pakaiDiskon = false)
        {
            var user = GetKasir();
            if (user == null) return RedirectToAction("Index", "Home");

            var orders = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.TableNumber == tableNumber && o.Status == "Siap")
                .ToList();

            if (!orders.Any())
            {
                TempData["Error"] = "Tidak ada pesanan yang siap dibayar di meja ini!";
                return RedirectToAction("Index");
            }

            // Cek uang cash (opsional tapi bagus)
            var totalSetelah = orders.Sum(o => o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan));
            if (metodeBayar.Contains("Cash") && uangDiterima < totalSetelah)
            {
                TempData["Error"] = "Uang diterima kurang dari total tagihan!";
                return RedirectToAction("Index");
            }

            var memberNama = orders.FirstOrDefault(o => !string.IsNullOrEmpty(o.MemberNama))?.MemberNama;
            Users? member = null;
            if (!string.IsNullOrEmpty(memberNama))
                member = _context.Users.FirstOrDefault(u => u.Nama == memberNama && u.Role == "Member");

            var diskonPersen = orders.FirstOrDefault(o => o.DiskonPersen > 0)?.DiskonPersen ?? 0;
            var pesanDiskon = diskonPersen > 0 ? $" (diskon {diskonPersen}% member)" : "";

            // === GENERATE RATING TOKEN DI SINI (SEBELUM UPDATE ORDER) ===
            var ratingToken = Guid.NewGuid().ToString("N")[..8].ToUpper();

            // Update semua order yang Siap
            foreach (var order in orders)
            {
                order.Status = "Lunas";
                order.SudahBayar = true;
                order.MetodeBayar = metodeBayar;
                order.BayarAt = DateTime.Now;
                order.RatingToken = ratingToken;           // ← penting
            }

            if (member != null)
            {
                member.TotalPembelian += 1;
                if (diskonPersen > 0)
                    member.DiskonAktif = false;
            }

            // Cek apakah masih ada order aktif di meja ini
            var masihAda = _context.Orders.Any(o =>
                o.TableNumber == tableNumber &&
                o.Status != "Lunas" &&
                !orders.Select(x => x.Id).Contains(o.Id));

            if (!masihAda)
            {
                var table = _context.Tables.FirstOrDefault(t => t.Number == tableNumber);
                if (table != null)
                {
                    table.IsOccupied = false;
                    table.OccupiedAt = null;
                }
            }

            _context.SaveChanges();

            // === SET TEMP DATA UNTUK VIEW ===
            TempData["Message"] = $"Pembayaran Meja {tableNumber} berhasil! Total: Rp {totalSetelah:N0}{pesanDiskon}. Metode: {metodeBayar}";
            TempData["RatingToken"] = ratingToken;
            TempData.Keep("RatingToken");   // ← Ini yang penting agar token tidak hilang

            return RedirectToAction("Index");
        }


        // =========================
        // PENDING COUNT (polling)
        // =========================
        public IActionResult PendingCount()
        {
            var count = _context.Orders.Count(o => o.Status == "Pending");
            return Json(new { count });
        }

        // =========================
        // RESET MEJA
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetMeja(int tableNumber)
        {
            var user = GetKasir();
            if (user == null) return RedirectToAction("Index", "Home");

            var table = _context.Tables.FirstOrDefault(t => t.Number == tableNumber);
            if (table != null)
            {
                table.IsOccupied = false;
                table.OccupiedAt = null;
                _context.SaveChanges();
            }

            TempData["Message"] = $"Meja {tableNumber} berhasil direset.";
            return RedirectToAction("Index");
        }

        // =========================
        // RESET SEMUA MEJA STUCK
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetMejaStuck()
        {
            var user = GetKasir();
            if (user == null) return RedirectToAction("Index", "Home");

            var occupiedTables = _context.Tables.Where(t => t.IsOccupied).ToList();
            int count = 0;

            foreach (var table in occupiedTables)
            {
                var hasActiveOrder = _context.Orders.Any(o =>
                    o.TableNumber == table.Number && o.Status != "Lunas");

                if (!hasActiveOrder)
                {
                    table.IsOccupied = false;
                    table.OccupiedAt = null;
                    count++;
                }
            }

            _context.SaveChanges();
            TempData["Message"] = $"{count} meja stuck berhasil direset.";
            return RedirectToAction("Index");
        }

        // DEBUG
        public IActionResult DebugTables()
        {
            var tables = _context.Tables.ToList();
            var orders = _context.Orders
                .Where(o => o.Status != "Lunas")
                .Select(o => new { o.Id, o.TableNumber, o.Status })
                .ToList();

            var result = tables.Select(t => new {
                t.Number,
                t.IsOccupied,
                t.OccupiedAt,
                ActiveOrders = orders.Where(o => o.TableNumber == t.Number).ToList()
            });

            return Json(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        }
        // =========================
        // TAKE AWAY — GET MENU LIST
        // =========================
        public IActionResult TakeAwayMenuList()
        {
            var user = GetKasir();
            if (user == null) return Json(new { error = "Unauthorized" });

            var menus = _context.Menus
                .Where(m => m.IsAvailable)
                .OrderBy(m => m.Kategori)
                .ThenBy(m => m.Nama)
                .AsNoTracking()
                .Select(m => new {
                    id = m.Id,
                    nama = m.Nama,
                    harga = m.Harga,
                    kategori = m.Kategori,
                    fotoPath = m.FotoPath,
                    deskripsi = m.Deskripsi
                })
                .ToList();

            return Json(menus);
        }

        // =========================
        // TAKE AWAY — BUAT ORDER
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TakeAwayOrder(string namaCustomer, string itemsJson, string metodeBayar, decimal uangDiterima)
        {
            var user = GetKasir();
            if (user == null) return RedirectToAction("Index", "Home");

            if (string.IsNullOrWhiteSpace(namaCustomer))
            {
                TempData["Error"] = "Nama customer tidak boleh kosong!";
                return RedirectToAction("Index");
            }

            // Parse items dari JSON
            List<TakeAwayItemDto>? items;
            try
            {
                items = System.Text.Json.JsonSerializer.Deserialize<List<TakeAwayItemDto>>(itemsJson);
            }
            catch
            {
                TempData["Error"] = "Data pesanan tidak valid!";
                return RedirectToAction("Index");
            }

            if (items == null || !items.Any())
            {
                TempData["Error"] = "Pesanan tidak boleh kosong!";
                return RedirectToAction("Index");
            }

            // Hitung nomor antrian hari ini
            var today = DateTime.Today;
            var lastAntrian = _context.Orders
                .Where(o => o.IsTakeAway && o.CreatedAt >= today)
                .OrderByDescending(o => o.NomorAntrian)
                .Select(o => o.NomorAntrian)
                .FirstOrDefault();
            var nomorAntrian = (lastAntrian ?? 0) + 1;

            // Ambil data menu dari DB (jangan percaya harga dari client)
            var menuIds = items.Select(i => i.MenuId).ToList();
            var menus = _context.Menus
                .Where(m => menuIds.Contains(m.Id))
                .ToDictionary(m => m.Id);

            // Hitung total
            decimal total = 0;
            foreach (var item in items)
            {
                if (!menus.ContainsKey(item.MenuId)) continue;
                total += menus[item.MenuId].Harga * item.Jumlah;
            }

            if (metodeBayar == "Cash" && uangDiterima < total)
            {
                TempData["Error"] = "Uang diterima kurang dari total tagihan!";
                return RedirectToAction("Index");
            }

            var ratingToken = Guid.NewGuid().ToString("N")[..8].ToUpper();

            // Buat order
            var order = new Order
            {
                NamaGuest = namaCustomer,
                TableNumber = 0,
                IsTakeAway = true,
                NomorAntrian = nomorAntrian,
                Status = "Pending",      // ← ubah dari "Lunas" ke "Pending"
                MetodeBayar = metodeBayar,
                SudahBayar = true,       // ← ini tetap true, udah bayar
                BayarAt = DateTime.Now,
                CreatedAt = DateTime.Now,
                RatingToken = ratingToken,
                OrderItems = items
                    .Where(i => menus.ContainsKey(i.MenuId))
                    .Select(i => new OrderItem
                    {
                        MenuId = i.MenuId,
                        Jumlah = i.Jumlah,
                        HargaSatuan = menus[i.MenuId].Harga
                    }).ToList()
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

            var kembalian = metodeBayar == "Cash" ? uangDiterima - total : 0;

            TempData["Message"] = $"Take Away #{nomorAntrian} atas nama {namaCustomer} berhasil! Total: Rp {total:N0}";
            TempData["RatingToken"] = ratingToken;
            TempData.Keep("RatingToken");

            // Kirim data struk ke view via TempData
            TempData["StrukTakeAway"] = System.Text.Json.JsonSerializer.Serialize(new
            {
                nomorAntrian,
                namaCustomer,
                total,
                bayar = uangDiterima,
                kembalian,
                metode = metodeBayar,
                ratingToken
            });

            return RedirectToAction("Index");
        }

        // =========================
        // TAKE AWAY — DETAIL (AJAX)
        // =========================
        public IActionResult DetailTakeAway(int orderId)
        {
            var user = GetKasir();
            if (user == null) return Json(new { error = "Unauthorized" });

            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Menu)
                .Where(o => o.Id == orderId && o.IsTakeAway)
                .AsNoTracking()
                .FirstOrDefault();

            if (order == null) return Json(new { error = "Order tidak ditemukan" });

            return Json(new
            {
                id = order.Id,
                nomorAntrian = order.NomorAntrian,
                namaGuest = order.NamaGuest,
                status = order.Status,
                total = order.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan),
                items = order.OrderItems.Select(oi => new {
                    namaMenu = oi.Menu.Nama,
                    jumlah = oi.Jumlah,
                    subtotal = oi.Jumlah * oi.HargaSatuan
                })
            });
        }

        // =========================
        // TAKE AWAY — LIST HARI INI
        // =========================
        public IActionResult TakeAwayHariIni()
        {
            var user = GetKasir();
            if (user == null) return Json(new { error = "Unauthorized" });

            var today = DateTime.Today;
            var orders = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.IsTakeAway
                    && o.CreatedAt >= today
                    && (o.Status == "Pending" || o.Status == "Diproses")) // ← tambahin ini
                .OrderBy(o => o.NomorAntrian)
                .AsNoTracking()
                .ToList();

            return Json(orders.Select(o => new
            {
                id = o.Id,
                nomorAntrian = o.NomorAntrian,
                namaGuest = o.NamaGuest,
                status = o.Status,
                total = o.OrderItems.Sum(oi => oi.Jumlah * oi.HargaSatuan),
                metode = o.MetodeBayar
            }));
        }
        public class TakeAwayItemDto
        {
            public int MenuId { get; set; }
            public int Jumlah { get; set; }
        }
    }
}