namespace AutoTJ.Entities;

public class Car
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public ModerationStatus Status { get; set; } = ModerationStatus.Published;

    public string Brand { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public int Year { get; set; }

    public decimal Price { get; set; }

    public int Mileage { get; set; }

    public string FuelType { get; set; } = string.Empty;

    public string Transmission { get; set; } = string.Empty;

    public string BodyType { get; set; } = string.Empty;

    public string Condition { get; set; } = string.Empty;

    public decimal? EngineVolume { get; set; }

    public string Drive { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int ViewCount { get; set; }

    public ICollection<CarImage> Images { get; set; } = new List<CarImage>();
}
