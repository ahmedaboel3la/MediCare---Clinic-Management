
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations;


public class LocalFileStorageService : IFileStorageService
{
    private readonly string _uploadPath;

    public LocalFileStorageService(IWebHostEnvironment environment)
    {
        _uploadPath = Path.Combine(
            environment.ContentRootPath,
            "Uploads",
            "MedicalDocuments");

        Directory.CreateDirectory(_uploadPath);
    }

    public async Task<string> UploadAsync(
        Stream fileStream,
        string fileName,
        string contentType)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        var allowedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png" };

        if (!allowedExtensions.Contains(extension))
            throw new InvalidOperationException("File type is not allowed.");

        if (fileStream.Length > 10 * 1024 * 1024)
            throw new InvalidOperationException("File size must not exceed 10 MB.");

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";

        var filePath = Path.Combine(_uploadPath, uniqueFileName);

        await using var outputStream = new FileStream(
            filePath,
            FileMode.Create,
            FileAccess.Write);

        await fileStream.CopyToAsync(outputStream);

        return uniqueFileName;
    }

    public async Task DeleteAsync(string fileName)
    {
        var safeFileName = Path.GetFileName(fileName);
        var filePath = Path.Combine(_uploadPath, safeFileName);

        if (File.Exists(filePath))
            File.Delete(filePath);

        await Task.CompletedTask;
    }
}
