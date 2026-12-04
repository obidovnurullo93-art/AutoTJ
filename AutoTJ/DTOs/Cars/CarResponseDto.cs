using AutoTJ.Entities;

namespace AutoTJ.DTOs.Cars;

public class CarResponseDto
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public ModerationStatus Status { get; set; }

    public string? Message { get; set; }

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

    public DateTime CreatedAt { get; set; }

    public int ViewCount { get; set; }

    public IReadOnlyCollection<string> ImageUrls { get; set; } = [];

    public string SellerName { get; set; } = string.Empty;

    public string? SellerPhone { get; set; }
}
