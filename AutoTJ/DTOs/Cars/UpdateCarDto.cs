using System.ComponentModel.DataAnnotations;

namespace AutoTJ.DTOs.Cars;

public class UpdateCarDto
{
    [Required, MaxLength(100)]
    public string Brand { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    [Range(1886, 2100)]
    public int Year { get; set; }

    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Mileage { get; set; }

    [Required, MaxLength(50)]
    public string FuelType { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Transmission { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string BodyType { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Condition { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.1", "20")]
    public decimal? EngineVolume { get; set; }

    [Required, MaxLength(50)]
    public string Drive { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Color { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public List<string> Images { get; set; } = [];
}
