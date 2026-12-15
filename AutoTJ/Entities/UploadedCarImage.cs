namespace AutoTJ.Entities;

/// <summary>
/// Запись о том, что файл изображения автомобиля с данным именем был загружен
/// именно этим пользователем через /api/cars/images. Без этой записи нельзя
/// доказать принадлежность файла — имя файла само по себе лишь GUID и ничего
/// не говорит о том, кто его загрузил.
/// </summary>
public class UploadedCarImage
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
