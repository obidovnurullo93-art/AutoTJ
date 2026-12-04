namespace AutoTJ.DTOs.Cars;

public class CarFilterOptionsDto
{
    public List<string> Brands { get; set; } = [];

    // Если запрос пришёл с параметром brand, здесь только модели этой марки
    // (для зависимого списка "Модель" в каталоге) — иначе все модели.
    public List<string> Models { get; set; } = [];

    public List<string> BodyTypes { get; set; } = [];

    public List<string> Cities { get; set; } = [];
}
