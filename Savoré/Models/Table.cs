namespace Savoré.Models
{
    public class Table
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public bool IsOccupied { get; set; } = false;
        public DateTime? OccupiedAt { get; set; }
        public string? OccupiedBy { get; set; }
    }
}