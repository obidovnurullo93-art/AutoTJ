using AutoTJ.Services.Uploads;

namespace AutoTJ.Tests;

public class UploadedFileStorageTests
{
    private static readonly string[] ImageExtensions = [".jpg", ".png", ".webp"];

    private static string CreateWebRoot()
    {
        var webRoot = Path.Combine(Path.GetTempPath(), "AutoTJTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(Path.Combine(webRoot, "uploads", "cars"));
        return webRoot;
    }

    [Fact]
    public void TryResolvePhysicalPath_AcceptsWellFormedCarImageUrl()
    {
        var webRoot = CreateWebRoot();
        var url = $"/uploads/cars/{Guid.NewGuid()}.jpg";

        var resolved = UploadedFileStorage.TryResolvePhysicalPath(
            url, UploadedFileStorage.CarImagesUrlPrefix, ImageExtensions, webRoot, out var fullPath);

        Assert.True(resolved);
        Assert.NotNull(fullPath);
        Assert.StartsWith(Path.Combine(webRoot, "uploads", "cars"), fullPath);
    }

    [Theory]
    [InlineData("/uploads/cars/../../appsettings.json")]
    [InlineData("/uploads/cars/..%2f..%2fappsettings.json")]
    [InlineData("/uploads/cars/../../../Program.cs")]
    public void TryResolvePhysicalPath_RejectsPathTraversalAttempts(string maliciousUrl)
    {
        var webRoot = CreateWebRoot();

        var resolved = UploadedFileStorage.TryResolvePhysicalPath(
            maliciousUrl, UploadedFileStorage.CarImagesUrlPrefix, ImageExtensions, webRoot, out var fullPath);

        Assert.False(resolved);
        Assert.Null(fullPath);
    }

    [Theory]
    [InlineData("/uploads/cars/not-a-guid.jpg")]
    [InlineData("/uploads/avatars/11111111-1111-1111-1111-111111111111.jpg")]
    [InlineData("/uploads/cars/11111111-1111-1111-1111-111111111111.exe")]
    [InlineData("/uploads/cars/subdir/11111111-1111-1111-1111-111111111111.jpg")]
    [InlineData((string?)null)]
    [InlineData("")]
    public void TryResolvePhysicalPath_RejectsAnythingThatDoesNotMatchTheExpectedFormat(string? url)
    {
        var webRoot = CreateWebRoot();

        var resolved = UploadedFileStorage.TryResolvePhysicalPath(
            url, UploadedFileStorage.CarImagesUrlPrefix, ImageExtensions, webRoot, out var fullPath);

        Assert.False(resolved);
        Assert.Null(fullPath);
    }

    [Fact]
    public void IsValidUploadUrl_RejectsWrongExtensionForTheTargetFolder()
    {
        // Файл с "правильным" именем формата {guid}.{ext}, но с расширением, не входящим
        // в список допустимых для этой папки (например, голосовой webm под /messages/images/).
        var voiceFileUnderImagesPrefix = $"/uploads/messages/images/{Guid.NewGuid()}.webm";

        var valid = UploadedFileStorage.IsValidUploadUrl(
            voiceFileUnderImagesPrefix,
            UploadedFileStorage.MessageImagesUrlPrefix,
            UploadedFileStorage.ImageExtensionsByContentType.Values.ToArray());

        Assert.False(valid);
    }

    [Fact]
    public void DeleteIfExists_RemovesOnlyTheResolvedFile()
    {
        var webRoot = CreateWebRoot();
        var carsDirectory = Path.Combine(webRoot, "uploads", "cars");
        var fileName = $"{Guid.NewGuid()}.jpg";
        var filePath = Path.Combine(carsDirectory, fileName);
        File.WriteAllText(filePath, "fake-image-content");

        var outsideFile = Path.Combine(webRoot, "secret.txt");
        File.WriteAllText(outsideFile, "should never be touched");

        var resolved = UploadedFileStorage.TryResolvePhysicalPath(
            $"/uploads/cars/{fileName}", UploadedFileStorage.CarImagesUrlPrefix, ImageExtensions, webRoot, out var fullPath);
        Assert.True(resolved);

        UploadedFileStorage.DeleteIfExists(fullPath);

        Assert.False(File.Exists(filePath));
        Assert.True(File.Exists(outsideFile));
    }
}
