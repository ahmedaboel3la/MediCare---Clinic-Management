using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Implementations;

/// <summary>
/// T29 – IFileStorageService on Azure Blob Storage (medical documents: test results, X-rays).
/// Used when "AzureStorage:ConnectionString" is configured; otherwise LocalFileStorageService
/// keeps files on disk (local development). Same rules as the local version so behaviour doesn't
/// change between environments. The container is private: files are read through the app, never by public URL.
/// </summary>
public class AzureBlobFileStorageService : IFileStorageService
{
    private static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png"];
    private const long MaxBytes = 10 * 1024 * 1024; // 10 MB

    private readonly BlobContainerClient _container;
    private bool _containerChecked;

    public AzureBlobFileStorageService(string connectionString, string containerName)
    {
        _container = new BlobContainerClient(connectionString, containerName);
    }

    public async Task<string> UploadAsync(Stream fileStream, string fileName, string contentType)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException("File type is not allowed.");

        if (fileStream.CanSeek && fileStream.Length > MaxBytes)
            throw new InvalidOperationException("File size must not exceed 10 MB.");

        await EnsureContainerAsync();

        // Random name: never trust the uploaded file name.
        var blobName = $"{Guid.NewGuid()}{extension}";
        await _container.GetBlobClient(blobName).UploadAsync(fileStream, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        });

        return blobName;
    }

    public async Task DeleteAsync(string fileName)
    {
        await EnsureContainerAsync();
        await _container.GetBlobClient(Path.GetFileName(fileName)).DeleteIfExistsAsync();
    }

    private async Task EnsureContainerAsync()
    {
        if (_containerChecked)
            return;

        await _container.CreateIfNotExistsAsync(PublicAccessType.None);
        _containerChecked = true;
    }
}
