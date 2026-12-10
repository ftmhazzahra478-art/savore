namespace Savoré.Models
{
    public class Users
    {
        public int Id { get; set; }

        public string Nama { get; set; } = string.Empty;

        // Simpan HASH password, bukan password asli
        public string Password { get; set; } = string.Empty;

        // Admin, Member, Kasir, Koki, Supervisor
        public string Role { get; set; } = "Member";

        // Untuk blokir akun
        public bool IsActive { get; set; } = true;

        // Monitoring performa staff
        public int TotalOrdersHandled { get; set; } = 0;

        // Waktu dibuat
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Terakhir login
        public DateTime? LastLoginAt { get; set; }
        public int TotalPembelian { get; set; } = 0;
        public bool DiskonAktif { get; set; } = false;
    }
}