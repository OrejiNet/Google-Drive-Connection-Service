// MIME types mirrored from the backend MimeTypes.cs

export const GoogleMime = {
  Docs: 'application/vnd.google-apps.document',
  Sheets: 'application/vnd.google-apps.spreadsheet',
  Slides: 'application/vnd.google-apps.presentation',
  Drawing: 'application/vnd.google-apps.drawing',
  Folder: 'application/vnd.google-apps.folder'
} as const;

export const ExportMime = {
  Docx: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
  Xlsx: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
  Pptx: 'application/vnd.openxmlformats-officedocument.presentationml.presentation',
  Pdf: 'application/pdf'
} as const;
