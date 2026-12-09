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

    /// <summary>"newest" (по умолчанию), "cheap" или "expensive".</summary>
    public string? SortBy { get; set; }

    private const int DefaultPageSize = 12;
    private const int MaxPageSize = 50;

    private int _page = 1;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    private int _pageSize = DefaultPageSize;

    // Клиент не может запросить произвольно большую страницу — значение всегда
    // ограничено разумным максимумом, независимо от того, что пришло в query string.
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => value
        };
    }
}
