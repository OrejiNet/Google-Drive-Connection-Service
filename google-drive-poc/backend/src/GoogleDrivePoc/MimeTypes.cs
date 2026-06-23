namespace GoogleDrivePoc;

public static class MimeTypes
{
    // Google Workspace native types
    public const string GoogleDocs   = "application/vnd.google-apps.document";
    public const string GoogleSheets = "application/vnd.google-apps.spreadsheet";
    public const string GoogleSlides = "application/vnd.google-apps.presentation";

    // Export targets
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string Pptx = "application/vnd.openxmlformats-officedocument.presentationml.presentation";
    public const string Pdf  = "application/pdf";
    public const string Csv  = "text/csv";
}
