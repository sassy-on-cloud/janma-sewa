using JanmaSewa.Models;
using JanmaSewa.ViewModels;

namespace JanmaSewa.Services;

public class DocumentStorageService(
    IWebHostEnvironment environment,
    ILogger<DocumentStorageService> logger)
{
    private static readonly IReadOnlyDictionary<string, string> ContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

    public async Task<IReadOnlyList<(string FieldName, string Error)>> ValidateAsync(
        BirthApplicationFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<(string FieldName, string Error)>();
        var files = GetFiles(model).ToList();
        var totalSize = files.Sum(item => item.File.Length);

        if ((model.OtherDocuments?.Count ?? 0) > DocumentUploadRules.MaximumOtherDocuments)
        {
            errors.Add((
                nameof(model.OtherDocuments),
                $"You can upload up to {DocumentUploadRules.MaximumOtherDocuments} other supporting documents."));
        }

        if (totalSize > DocumentUploadRules.MaximumTotalSizeBytes)
        {
            errors.Add((
                string.Empty,
                "The total size of all uploaded documents cannot exceed 20 MB."));
        }

        foreach (var item in files)
        {
            var extension = Path.GetExtension(item.File.FileName);
            if (!ContentTypes.ContainsKey(extension))
            {
                errors.Add((item.FieldName, "Only PDF, JPG, JPEG, or PNG files are accepted."));
                continue;
            }

            if (item.File.Length == 0)
            {
                errors.Add((item.FieldName, "The selected file is empty."));
                continue;
            }

            if (item.File.Length > DocumentUploadRules.MaximumFileSizeBytes)
            {
                errors.Add((item.FieldName, "Each file must be 5 MB or smaller."));
                continue;
            }

            if (!await HasExpectedSignatureAsync(item.File, extension, cancellationToken))
            {
                errors.Add((item.FieldName, "The file contents do not match its PDF, JPG, JPEG, or PNG extension."));
            }
        }

        return errors;
    }

    public async Task<IReadOnlyList<UploadedDocument>> StoreAsync(
        Guid applicationId,
        BirthApplicationFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(model, cancellationToken);
        if (errors.Count > 0)
        {
            throw new InvalidDataException("Document validation failed before storage.");
        }

        var directory = GetApplicationDirectory(applicationId);
        var storedDocuments = new List<UploadedDocument>();
        var storedFileNames = new List<string>();
        try
        {
            Directory.CreateDirectory(directory);

            foreach (var item in GetFiles(model))
            {
                var extension = Path.GetExtension(item.File.FileName).ToLowerInvariant();
                var storedFileName = $"{Guid.NewGuid():N}{extension}";
                var fullPath = Path.Combine(directory, storedFileName);
                storedFileNames.Add(storedFileName);

                await using var destination = new FileStream(
                    fullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true);
                await item.File.CopyToAsync(destination, cancellationToken);

                storedDocuments.Add(new UploadedDocument
                {
                    Id = Guid.NewGuid(),
                    BirthApplicationId = applicationId,
                    DocumentType = item.DocumentType,
                    StoredFileName = storedFileName,
                    ContentType = ContentTypes[extension],
                    FileSizeBytes = item.File.Length,
                    UploadedAtUtc = DateTime.UtcNow
                });
            }

            return storedDocuments;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            TryDeleteStoredFiles(applicationId, storedFileNames);
            throw;
        }
    }

    public bool HasSelectedFiles(BirthApplicationFormViewModel model)
    {
        return GetFiles(model).Any();
    }

    public string GetStoredFilePath(Guid applicationId, UploadedDocument document)
    {
        if (!IsGeneratedFileName(document.StoredFileName))
        {
            throw new InvalidOperationException("The stored document name is invalid.");
        }

        var directory = Path.GetFullPath(GetApplicationDirectory(applicationId));
        var fullPath = Path.GetFullPath(Path.Combine(directory, document.StoredFileName));
        var relativePath = Path.GetRelativePath(directory, fullPath);
        if (Path.IsPathRooted(relativePath)
            || relativePath == ".."
            || relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The stored document path is outside its private directory.");
        }

        return fullPath;
    }

    public void TryDeleteStoredFiles(Guid applicationId, IEnumerable<string> storedFileNames)
    {
        var directory = GetApplicationDirectory(applicationId);
        foreach (var storedFileName in storedFileNames)
        {
            if (!IsGeneratedFileName(storedFileName))
            {
                logger.LogWarning(
                    "Skipped deletion of an invalid stored document name for application {ApplicationId}.",
                    applicationId);
                continue;
            }

            try
            {
                var path = Path.Combine(directory, storedFileName);
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogError(
                    exception,
                    "Could not remove a private document for application {ApplicationId}.",
                    applicationId);
            }
        }
    }

    public void TryDeleteApplicationFiles(Guid applicationId)
    {
        var directory = GetApplicationDirectory(applicationId);
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(
                exception,
                "Could not remove private document files for application {ApplicationId}.",
                applicationId);
        }
    }

    private string GetApplicationDirectory(Guid applicationId)
    {
        return Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            "PrivateUploads",
            "BirthApplications",
            applicationId.ToString("N"));
    }

    private static bool IsGeneratedFileName(string fileName)
    {
        return Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _)
            && Path.GetFileName(fileName) == fileName
            && ContentTypes.ContainsKey(Path.GetExtension(fileName));
    }

    private static IEnumerable<(IFormFile File, string FieldName, SupportingDocumentType DocumentType)> GetFiles(
        BirthApplicationFormViewModel model)
    {
        if (model.HospitalBirthReport is { } hospitalReport && IsSelected(hospitalReport))
        {
            yield return (hospitalReport, nameof(model.HospitalBirthReport), SupportingDocumentType.HospitalBirthReport);
        }

        if (model.FatherCitizenshipDocument is { } fatherDocument && IsSelected(fatherDocument))
        {
            yield return (fatherDocument, nameof(model.FatherCitizenshipDocument), SupportingDocumentType.FatherCitizenship);
        }

        if (model.MotherCitizenshipDocument is { } motherDocument && IsSelected(motherDocument))
        {
            yield return (motherDocument, nameof(model.MotherCitizenshipDocument), SupportingDocumentType.MotherCitizenship);
        }

        foreach (var otherDocument in model.OtherDocuments?.Where(IsSelected) ?? [])
        {
            yield return (otherDocument, nameof(model.OtherDocuments), SupportingDocumentType.Other);
        }
    }

    private static bool IsSelected(IFormFile file)
    {
        return file.Length > 0 || !string.IsNullOrWhiteSpace(file.FileName);
    }

    private static async Task<bool> HasExpectedSignatureAsync(
        IFormFile file,
        string extension,
        CancellationToken cancellationToken)
    {
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(), cancellationToken);

        return extension.ToLowerInvariant() switch
        {
            ".pdf" => bytesRead >= 5
                && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44
                && header[3] == 0x46 && header[4] == 0x2D,
            ".jpg" or ".jpeg" => bytesRead >= 3
                && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8
                && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            _ => false
        };
    }
}
