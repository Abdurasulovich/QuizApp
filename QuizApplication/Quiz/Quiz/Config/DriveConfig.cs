namespace Quiz.Config;

/// <summary>
/// Google Drive settings. The app downloads every .docx (or Google Doc) file
/// in this folder and shows each file as one subject.
///
/// 1. Put the test files in one Google Drive folder.
/// 2. Share the folder: "Anyone with the link" → Viewer.
/// 3. FolderId is the last part of the folder link:
///    https://drive.google.com/drive/folders/&lt;FOLDER_ID&gt;
/// 4. ApiKey: Google Cloud Console → APIs &amp; Services → enable "Google Drive API"
///    → Credentials → Create credentials → API key (restrict it to Google Drive API).
/// </summary>
public static class DriveConfig
{
    public const string FolderId = "1MD3oD8Q9cCErGYOboxfQr3j32zYRTR4m";
    public const string ApiKey = "AIzaSyBhJKxGDFlgFVPIyPhTTdskJ6DfOTaM4YQ";

    public static bool IsConfigured =>
        !FolderId.StartsWith("PUT_", StringComparison.Ordinal) &&
        !ApiKey.StartsWith("PUT_", StringComparison.Ordinal);
}
