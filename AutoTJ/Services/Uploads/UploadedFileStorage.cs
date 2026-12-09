using System.Text.RegularExpressions;

namespace AutoTJ.Services.Uploads;

/// <summary>
/// Общая точка для сохранения загруженных файлов (фото авто, аватары, вложения
/// сообщений) и для безопасного разрешения публичного URL обратно в физический путь.
/// Любое удаление файла с диска по URL, пришедшему от клиента, обязано проходить
/// через <see cref="TryResolvePhysicalPath"/> — это единственное место, где
/// проверяются формат имени файла и принадлежность пути нужной папке (защита от
/// Path Traversal и удаления произвольных файлов сервера).
/// </summary>
public static class UploadedFileStorage
{
    public const string CarImagesUrlPrefix = "/uploads/cars/";
    public const string AvatarsUrlPrefix = "/uploads/avatars/";
    public const string MessageImagesUrlPrefix = "/uploads/messages/images/";
    public const string MessageVoiceUrlPrefix = "/uploads/messages/voice/";

    public static readonly IReadOnlyDictionary<string, string> ImageExtensionsByContentType = new Dictionary<string, string>
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    public static readonly IReadOnlyDictionary<string, string> AudioExtensionsByContentType = new Dictionary<string, string>
    {
        ["audio/webm"] = ".webm",
        ["audio/ogg"] = ".ogg",
        ["audio/mp4"] = ".m4a",
        ["audio/mpeg"] = ".mp3",
        ["audio/wav"] = ".wav",
        ["audio/x-wav"] = ".wav"
    };

    // Имя файла всегда генерируется сервером как {Guid}{расширение} (см. SaveAsync) —
    // любой URL, не соответствующий этому формату, не может быть легитимной загрузкой.
    private static readonly Regex SafeFileNamePattern = new(
        @"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\.[A-Za-z0-9]+$",
        RegexOptions.Compiled);

    public static async Task<string> SaveAsync(
        IFormFile file,
        string directory,
        string extension,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(directory, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream, cancellationToken);

        return fileName;
    }

    /// <summary>
    /// Проверяет только формат URL (без обращения к диску) — пригодно для валидации
    /// ссылок на вложения, которые сохраняются в базу (сообщения), но файл которых
    /// физически сохранён не этим процессом/запросом.
    /// </summary>
    public static bool IsValidUploadUrl(string? url, string urlPrefix, IReadOnlyCollection<string> allowedExtensions)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var fileName = Path.GetFileName(url);
        if (string.IsNullOrEmpty(fileName) || !SafeFileNamePattern.IsMatch(fileName))
        {
            return false;
        }

        // Сравниваем URL целиком с "префикс + имя файла" — это отсекает попытки
        // протащить вложенные сегменты пути (в т.ч. "..") между префиксом и именем
        // файла, которые прошли бы более слабую проверку через StartsWith.
        if (!string.Equals(url, urlPrefix + fileName, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var extension = Path.GetExtension(fileName);
        return allowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Разрешает публичный URL (например, "/uploads/cars/{guid}.jpg") в физический путь
    /// на диске, гарантируя, что итоговый путь остаётся внутри целевой папки загрузок.
    /// Возвращает false для любого URL с недопустимым форматом или попыткой выйти за
    /// пределы папки (Path Traversal) — в этом случае удалять/читать файл нельзя.
    /// </summary>
    public static bool TryResolvePhysicalPath(
        string? url,
        string urlPrefix,
        IReadOnlyCollection<string> allowedExtensions,
        string webRootPath,
        out string? fullPath)
    {
        fullPath = null;

        if (!IsValidUploadUrl(url, urlPrefix, allowedExtensions))
        {
            return false;
        }

        var fileName = Path.GetFileName(url)!;
        var directory = Path.Combine(webRootPath, urlPrefix.Trim('/').Replace('/', Path.DirectorySeparatorChar));
        var fullDirectory = Path.GetFullPath(directory + Path.DirectorySeparatorChar);
        var candidate = Path.GetFullPath(Path.Combine(directory, fileName));

        if (!candidate.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }

    public static void DeleteIfExists(string? fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
        {
            return;
        }

        try
        {
            File.Delete(fullPath);
        }
        catch (IOException)
        {
            // Файл может быть временно занят — это не критично для операции, вызвавшей удаление.
        }
    }
}
