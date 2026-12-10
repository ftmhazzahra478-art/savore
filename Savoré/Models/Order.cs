using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Savoré.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string NamaGuest { get; set; } = string.Empty;
        public int TableNumber { get; set; }

        // Pending → Diproses → Siap → Lunas
        public string Status { get; set; } = "Pending";

        // Pembayaran
        public string? MetodeBayar { get; set; }
        public bool SudahBayar { get; set; } = false;
        public DateTime? BayarAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // === MEMBER LOYALTY ===
        public string? MemberNama { get; set; }       // nama member kalau bukan guest
        public int DiskonPersen { get; set; } = 0;    // 0 atau 15
        public string? RatingToken { get; set; }
        public bool SudahDirating { get; set; } = false;
        public bool IsTakeAway { get; set; } = false;
        public int? NomorAntrian { get; set; }

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order Order { get; set; } = null!;
        public int MenuId { get; set; }
        public Menu Menu { get; set; } = null!;
        public int Jumlah { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal HargaSatuan { get; set; }

        public ICollection<OrderItemIngredient> OrderItemIngredients { get; set; } = new List<OrderItemIngredient>();
    }

    public class OrderItemIngredient
    {
        public int Id { get; set; }
        public int OrderItemId { get; set; }
        public OrderItem OrderItem { get; set; } = null!;
        public int IngredientId { get; set; }
        public Ingredient Ingredient { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Jumlah { get; set; }
    }
}