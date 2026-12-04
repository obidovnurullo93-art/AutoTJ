namespace AutoTJ.Entities;

public class CarImage
{
    public Guid Id { get; set; }

    public string ImageUrl { get; set; } = string.Empty;

    public bool IsMain { get; set; }

    public Guid CarId { get; set; }

    public Car Car { get; set; } = null!;
}
