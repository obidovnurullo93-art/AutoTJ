namespace AutoTJ.DTOs.Cars;

public class CarSearchQuery
{
    public string? Search { get; set; }

    public List<string>? Brands { get; set; }

    public List<string>? Models { get; set; }

    public string? City { get; set; }

    public decimal? PriceFrom { get; set; }

    public decimal? PriceTo { get; set; }

    public int? YearFrom { get; set; }

    public int? YearTo { get; set; }

    public int? MileageFrom { get; set; }

    public int? MileageTo { get; set; }

    public string? Transmission { get; set; }

    public string? FuelType { get; set; }

    public decimal? EngineVolume { get; set; }

    public string? Drive { get; set; }

    public string? Category { get; set; }

    public string? BodyType { get; set; }
}
