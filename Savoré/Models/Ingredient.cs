using Savoré.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Savoré.Models
{
    public class Ingredient
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Nama { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Satuan { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Stok { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal StokMinimum { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public ICollection<MenuIngredient> MenuIngredients { get; set; } = new List<MenuIngredient>();
    }
}