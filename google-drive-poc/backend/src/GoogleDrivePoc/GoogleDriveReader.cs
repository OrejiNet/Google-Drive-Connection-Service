using Google.Apis.Download;
using Google.Apis.Drive.v3;

namespace GoogleDrivePoc;

public sealed record DriveFileDto(string? Id, string? Name, string? MimeType, long? Size, DateTimeOffset? ModifiedTime);

public sealed record DriveFilePage(IReadOnlyList<DriveFileDto> Files, string? NextPageToken);

public sealed record DriveContent(byte[] Content, string ContentType, string FileName);

public static class GoogleDriveReader
{
    private const string WorkspacePrefix = "application/vnd.google-apps.";

    /// <summary>
    /// Lists one page of files. When <paramref name="parentId"/> is provided, only the direct children of
    /// that folder are returned. <paramref name="pageToken"/> drives Google Drive's server-side pagination;
    /// the returned <see cref="DriveFilePage.NextPageToken"/> is null on the last page.
    /// </summary>
    public static async Task<DriveFilePage> ListFilesAsync(
        DriveService service, int pageSize, string? parentId, string? pageToken, CancellationToken ct)
    {
        var request = service.Files.List();
        request.PageSize = pageSize;
        request.Fields = "nextPageToken, files(id, name, mimeType, size, modifiedTime)";
        request.OrderBy = "folder,name";

        if (!string.IsNullOrWhiteSpace(parentId))
            request.Q = $"'{parentId}' in parents and trashed = false";

        if (!string.IsNullOrWhiteSpace(pageToken))
            request.PageToken = pageToken;

        var result = await request.ExecuteAsync(ct);

        var files = result.Files?
            .Select(f => new DriveFileDto(f.Id, f.Name, f.MimeType, f.Size, f.ModifiedTimeDateTimeOffset))
            .ToList() ?? [];

        return new DriveFilePage(files, result.NextPageToken);
    }

    /// <summary>
    /// Downloads a regular (binary) file. Returns null for Google Workspace native files, which cannot be
    /// downloaded directly and must go through <see cref="ExportAsync"/>.
    /// </summary>
    public static async Task<DriveContent?> DownloadAsync(DriveService service, string fileId, CancellationToken ct)
    {
        var meta = await GetMetadataAsync(service, fileId, ct);

        if (meta.MimeType is not null && meta.MimeType.StartsWith(WorkspacePrefix, StringComparison.Ordinal))
            return null;

        var mediaRequest = service.Files.Get(fileId);
        using var ms = new MemoryStream();
        var progress = await mediaRequest.DownloadAsync(ms, ct);
        EnsureCompleted(progress);

        return new DriveContent(ms.ToArray(), meta.MimeType ?? "application/octet-stream", meta.Name ?? fileId);
    }

    /// <summary>Exports a Google Workspace native file (Docs/Sheets/Slides) to the requested MIME type.</summary>
    public static async Task<DriveContent> ExportAsync(DriveService service, string fileId, string mimeType, CancellationToken ct)
    {
        var meta = await GetMetadataAsync(service, fileId, ct);

        var exportRequest = service.Files.Export(fileId, mimeType);
        using var ms = new MemoryStream();
        var progress = await exportRequest.DownloadAsync(ms, ct);
        EnsureCompleted(progress);

        var fileName = (meta.Name ?? fileId) + ExtensionFor(mimeType);
        return new DriveContent(ms.ToArray(), mimeType, fileName);
    }

    private static async Task<Google.Apis.Drive.v3.Data.File> GetMetadataAsync(
        DriveService service, string fileId, CancellationToken ct)
    {
        var request = service.Files.Get(fileId);
        request.Fields = "id, name, mimeType";
        return await request.ExecuteAsync(ct);
    }

    private static void EnsureCompleted(IDownloadProgress progress)
    {
        if (progress.Status != DownloadStatus.Completed)
            throw progress.Exception ?? new InvalidOperationException("Drive transfer did not complete.");
    }

    private static string ExtensionFor(string mimeType) => mimeType switch
    {
        MimeTypes.Docx => ".docx",
        MimeTypes.Xlsx => ".xlsx",
        MimeTypes.Pptx => ".pptx",
        MimeTypes.Pdf => ".pdf",
        MimeTypes.Csv => ".csv",
        _ => string.Empty
    };
}
