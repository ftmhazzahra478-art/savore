using Savoré.Models;
using System.ComponentModel.DataAnnotations.Schema;

namespace Savoré.Models
{
    // Tabel relasi Menu <-> Ingredient (berapa banyak ingredient dipakai per menu)
    public class MenuIngredient
    {
        public int Id { get; set; }

        public int MenuId { get; set; }
        public Menu Menu { get; set; } = null!;

        public int IngredientId { get; set; }
        public Ingredient Ingredient { get; set; } = null!;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Jumlah { get; set; } // berapa banyak ingredient dipakai untuk 1 porsi menu
    }
}