
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using ShadowTraceAPI.DTOs.Evidence;
using ShadowTraceAPI.Entities;
using ShadowTraceAPI.Exceptions;
using ShadowTraceAPI.Interfaces;

namespace ShadowTraceAPI.Services;

public class EvidenceService : IEvidenceService
{
    private readonly IEvidenceRepository _repository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ActivityLogger _activityLogger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    private const string BucketName = "evidence";
    private const long MaxFileSize = 5 * 1024 * 1024;

    public EvidenceService(
        IEvidenceRepository repository,
        ICurrentUserService currentUserService,
        ActivityLogger activityLogger,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _repository = repository;
        _currentUserService = currentUserService;
        _activityLogger = activityLogger;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    private string GetSupabaseUrl()
    {
        var url = _configuration["SUPABASE_URL"];

        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidOperationException("SUPABASE_URL is not configured.");

        return url.TrimEnd('/');
    }

    private string GetServiceRoleKey()
    {
        var key = _configuration["SUPABASE_SERVICE_ROLE_KEY"];

        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException(
                "SUPABASE_SERVICE_ROLE_KEY is not configured.");

        return key;
    }

    private HttpRequestMessage CreateStorageRequest(
        HttpMethod method,
        string endpoint)
    {
        var request = new HttpRequestMessage(
            method,
            $"{GetSupabaseUrl()}/storage/v1/{endpoint}");

        var key = GetServiceRoleKey();

        request.Headers.Add("apikey", key);
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", key);

        return request;
    }

    private static string ValidateAndGetExtension(IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new InvalidOperationException("Please select a file.");

        if (file.Length > MaxFileSize)
            throw new InvalidOperationException(
                "Maximum allowed file size is 5 MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (extension is not ".jpg" and not ".jpeg" and not ".png" and not ".pdf")
            throw new InvalidOperationException(
                "Only JPG, PNG and PDF files are allowed.");

        return extension;
    }

    private static string GetContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".pdf" => "application/pdf",
            _ => throw new InvalidOperationException("Unsupported file type.")
        };
    }

    private static string NormalizeStoragePath(string? storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath))
            return string.Empty;

        var path = storagePath.Replace('\\', '/').TrimStart('/');

        if (path.StartsWith("evidence/", StringComparison.OrdinalIgnoreCase))
            path = path["evidence/".Length..];

        return path;
    }

    private async Task UploadToSupabaseAsync(
        IFormFile file,
        string fileName)
    {
        var extension = Path.GetExtension(fileName);
        var contentType = GetContentType(extension);

        using var request = CreateStorageRequest(
            HttpMethod.Post,
            $"object/{BucketName}/{Uri.EscapeDataString(fileName)}");

        request.Headers.Add("x-upsert", "false");

        await using var stream = file.OpenReadStream();

        using var content = new StreamContent(stream);
        content.Headers.ContentType =
            new MediaTypeHeaderValue(contentType);

        request.Content = content;

        using var response = await _httpClientFactory
            .CreateClient()
            .SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            throw new InvalidOperationException(
                $"Supabase upload failed: {error}");
        }
    }

    private async Task DeleteFromSupabaseAsync(string? storagePath)
    {
        var fileName = NormalizeStoragePath(storagePath);

        if (string.IsNullOrWhiteSpace(fileName))
            return;

        using var request = CreateStorageRequest(
            HttpMethod.Delete,
            $"object/{BucketName}");

        request.Content = JsonContent.Create(new
        {
            prefixes = new[] { fileName }
        });

        using var response = await _httpClientFactory
            .CreateClient()
            .SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            throw new InvalidOperationException(
                $"Supabase file deletion failed: {error}");
        }
    }

    public async Task<EvidenceResponse> CreateAsync(
        CreateEvidenceRequest request)
    {
        if (!await _repository.InvestigationCaseExistsAsync(
            request.InvestigationCaseId))
        {
            throw new NotFoundException("Investigation Case not found.");
        }

        var extension = ValidateAndGetExtension(request.File);
        var uniqueFileName = $"{Guid.NewGuid()}{extension}";

        await UploadToSupabaseAsync(request.File, uniqueFileName);

        Evidence evidence;

        try
        {
            evidence = new Evidence
            {
                InvestigationCaseId = request.InvestigationCaseId,
                Title = request.Title,
                Description = request.Description,
                EvidenceType = request.EvidenceType,
                FileName = uniqueFileName,
                StoragePath = uniqueFileName,
                UploadedById = _currentUserService.UserId,
                UploadedAt = DateTime.UtcNow
            };

            evidence = await _repository.CreateAsync(evidence);
        }
        catch
        {
            await DeleteFromSupabaseAsync(uniqueFileName);
            throw;
        }

        await _activityLogger.LogAsync(
            evidence.InvestigationCaseId,
            "Evidence",
            evidence.Title,
            "Create",
            $"Evidence {evidence.Title} was uploaded.");

        return MapToResponse(evidence);
    }

    public async Task<List<EvidenceSummaryResponse>> GetAllAsync()
    {
        var evidence = await _repository.GetAllAsync();

        return evidence.Select(e => new EvidenceSummaryResponse
        {
            Id = e.Id,
            Title = e.Title,
            EvidenceType = e.EvidenceType,
            UploadedAt = e.UploadedAt
        }).ToList();
    }

    public async Task<EvidenceResponse?> GetByIdAsync(int id)
    {
        var evidence = await _repository.GetByIdAsync(id);

        if (evidence == null)
            return null;

        return MapToResponse(evidence);
    }

    public async Task<EvidenceResponse?> UpdateAsync(
        int id,
        UpdateEvidenceRequest request)
    {
        var evidence = await _repository.GetByIdAsync(id);

        if (evidence == null)
            return null;

        evidence.Title = request.Title;
        evidence.Description = request.Description;
        evidence.EvidenceType = request.EvidenceType;

        string? newFileName = null;
        var oldStoragePath = evidence.StoragePath;

        if (request.File != null)
        {
            var extension = ValidateAndGetExtension(request.File);
            newFileName = $"{Guid.NewGuid()}{extension}";

            await UploadToSupabaseAsync(request.File, newFileName);

            evidence.FileName = newFileName;
            evidence.StoragePath = newFileName;
        }

        try
        {
            await _repository.UpdateAsync(evidence);
        }
        catch
        {
            if (newFileName != null)
                await DeleteFromSupabaseAsync(newFileName);

            throw;
        }

        if (newFileName != null)
            await DeleteFromSupabaseAsync(oldStoragePath);

        await _activityLogger.LogAsync(
            evidence.InvestigationCaseId,
            "Evidence",
            evidence.Title,
            "Update",
            $"Evidence '{evidence.Title}' was updated.");

        return MapToResponse(evidence);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var evidence = await _repository.GetByIdAsync(id);

        if (evidence == null)
            return false;

        await DeleteFromSupabaseAsync(evidence.StoragePath);

        await _repository.DeleteAsync(evidence);

        await _activityLogger.LogAsync(
            evidence.InvestigationCaseId,
            "Evidence",
            evidence.Title,
            "Delete",
            $"Evidence '{evidence.Title}' was deleted.");

        return true;
    }

    public async Task<List<EvidenceSummaryResponse>> GetByCaseIdAsync(
        int caseId)
    {
        var evidence = await _repository.GetByCaseIdAsync(caseId);

        return evidence.Select(e => new EvidenceSummaryResponse
        {
            Id = e.Id,
            Title = e.Title,
            EvidenceType = e.EvidenceType,
            UploadedAt = e.UploadedAt
        }).ToList();
    }

    private static EvidenceResponse MapToResponse(Evidence evidence)
    {
        return new EvidenceResponse
        {
            Id = evidence.Id,
            InvestigationCaseId = evidence.InvestigationCaseId,
            Title = evidence.Title,
            Description = evidence.Description,
            EvidenceType = evidence.EvidenceType,
            FileName = evidence.FileName,
            StoragePath = evidence.StoragePath,
            UploadedById = evidence.UploadedById,
            UploadedAt = evidence.UploadedAt
        };
    }
}
