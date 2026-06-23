using Microsoft.AspNetCore.Http.HttpResults;

namespace GoogleDrivePoc;

/// <summary>
/// Google Drive file operations: list (paged), download binary files, and export Google Workspace
/// native files (Docs/Sheets/Slides) to a target MIME type.
/// </summary>
public static class DriveFilesEndpoints
{
    // POC: a single fixed user identity. In a real app this comes from the authenticated user (JWT).
    private const string PocUserId = "poc-user";

    public static void Map(WebApplication app)
    {
        var group = app
            .MapGroup("/api/v1/drive")
            .WithTags("Drive Files");

        group.MapGet("/files", ListFiles);
        group.MapGet("/files/{fileId}/download", DownloadFile);
        group.MapGet("/files/{fileId}/export", ExportFile);
    }

    /// <summary>
    /// Lists one page of files (root or a folder's children) for the file picker.
    /// </summary>
    private static async Task<Results<Ok<DriveFilePage>, ProblemHttpResult>> ListFiles(
        GoogleConnectorService connector,
        string? parentId,
        string? pageToken,
        int? pageSize,
        CancellationToken cancellationToken)
    {
        var drive = await connector.TryCreateDriveServiceAsync(PocUserId, cancellationToken);
        if (drive is null)
            return TypedResults.Problem(
                "No Google account connected yet. Complete the connect flow first.",
                statusCode: StatusCodes.Status409Conflict);

        var size = Math.Clamp(pageSize ?? 10, 1, 100);
        var page = await GoogleDriveReader.ListFilesAsync(drive, size, parentId, pageToken, cancellationToken);

        return TypedResults.Ok(page);
    }

    /// <summary>
    /// Downloads a regular (binary) file's content. Google Workspace docs must use /export instead.
    /// </summary>
    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> DownloadFile(
        GoogleConnectorService connector,
        string fileId,
        CancellationToken cancellationToken)
    {
        var drive = await connector.TryCreateDriveServiceAsync(PocUserId, cancellationToken);
        if (drive is null)
            return TypedResults.Problem(
                "No Google account connected yet. Complete the connect flow first.",
                statusCode: StatusCodes.Status409Conflict);

        DriveContent? content;
        try
        {
            content = await GoogleDriveReader.DownloadAsync(drive, fileId, cancellationToken);
        }
        catch
        {
            return TypedResults.Problem(
                "Failed to download this file from Google Drive.",
                statusCode: StatusCodes.Status502BadGateway);
        }

        if (content is null)
            return TypedResults.Problem(
                "This is a Google Workspace file (Docs/Sheets/Slides) and cannot be downloaded directly. Use /export with a target mimeType.",
                statusCode: StatusCodes.Status409Conflict);

        return TypedResults.File(content.Content, content.ContentType, content.FileName);
    }

    /// <summary>
    /// Exports a Google Workspace native file (Docs/Sheets/Slides) to the requested MIME type.
    /// </summary>
    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> ExportFile(
        GoogleConnectorService connector,
        string fileId,
        string? mimeType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mimeType))
            return TypedResults.Problem(
                "Query parameter 'mimeType' is required (e.g. application/pdf).",
                statusCode: StatusCodes.Status400BadRequest);

        var drive = await connector.TryCreateDriveServiceAsync(PocUserId, cancellationToken);
        if (drive is null)
            return TypedResults.Problem(
                "No Google account connected yet. Complete the connect flow first.",
                statusCode: StatusCodes.Status409Conflict);

        DriveContent content;
        try
        {
            content = await GoogleDriveReader.ExportAsync(drive, fileId, mimeType, cancellationToken);
        }
        catch
        {
            return TypedResults.Problem(
                "Failed to export this file. Folders, shortcuts and non-Workspace files cannot be exported.",
                statusCode: StatusCodes.Status502BadGateway);
        }

        return TypedResults.File(content.Content, content.ContentType, content.FileName);
    }
}
