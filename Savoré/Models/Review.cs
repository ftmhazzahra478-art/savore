using Savoré.Models;
namespace Savoré.Models;

public class Review
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public string NamaGuest { get; set; } = string.Empty;
    public int Rating { get; set; } // 1-5
    public string? Komentar { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}