using Savoré.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Savoré.Models
{
    public class Menu
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Nama { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Harga { get; set; }

        [Required]
        [MaxLength(50)]
        public string Kategori { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Deskripsi { get; set; }

        public string? FotoPath { get; set; }

        public bool IsAvailable { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<MenuIngredient> MenuIngredients { get; set; } = new List<MenuIngredient>();
    }
}