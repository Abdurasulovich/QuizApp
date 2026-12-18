using System.Net;
using System.Text.Json;
using Quiz.Config;

namespace Quiz.Services;

/// <summary>
/// Reads a public ("anyone with the link") Google Drive folder with the Drive v3 REST API
/// and an API key. No Google sign-in is needed on the phones.
/// </summary>
public class GoogleDriveService : IDriveService
{
    private const string ApiBase = "https://www.googleapis.com/drive/v3/files";
    private const string DocxMime = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const string GoogleDocMime = "application/vnd.google-apps.document";

    private readonly HttpClient _http;

    public GoogleDriveService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<DriveFile>> ListTestFilesAsync(CancellationToken ct = default)
    {
        if (!DriveConfig.IsConfigured)
            throw new DriveException("Google Drive sozlanmagan (Config/DriveConfig.cs).");

        var files = new List<DriveFile>();
        string? pageToken = null;
        string q = Uri.EscapeDataString(
            $"'{DriveConfig.FolderId}' in parents and trashed = false and " +
            $"(mimeType = '{DocxMime}' or mimeType = '{GoogleDocMime}')");

        do
        {
            string url = $"{ApiBase}?q={q}" +
                         "&fields=nextPageToken,files(id,name,mimeType,modifiedTime,md5Checksum)" +
                         "&pageSize=1000&supportsAllDrives=true&includeItemsFromAllDrives=true" +
                         $"&key={DriveConfig.ApiKey}" +
                         (pageToken is null ? "" : $"&pageToken={Uri.EscapeDataString(pageToken)}");

            using var response = await _http.GetAsync(url, ct);
            await EnsureSuccessAsync(response, ct);

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = json.RootElement;

            if (root.TryGetProperty("files", out var arr))
            {
                foreach (var f in arr.EnumerateArray())
                {
                    string id = f.GetProperty("id").GetString() ?? "";
                    string name = f.GetProperty("name").GetString() ?? "";
                    string mime = f.GetProperty("mimeType").GetString() ?? "";
                    string version =
                        (f.TryGetProperty("md5Checksum", out var md5) ? md5.GetString() : null) ??
                        (f.TryGetProperty("modifiedTime", out var mod) ? mod.GetString() : null) ??
                        "";
                    if (id.Length > 0) files.Add(new DriveFile(id, name, mime, version));
                }
            }

            pageToken = root.TryGetProperty("nextPageToken", out var tok) ? tok.GetString() : null;
        }
        while (!string.IsNullOrEmpty(pageToken));

        return files;
    }

    public async Task<byte[]> DownloadDocxAsync(DriveFile file, CancellationToken ct = default)
    {
        string id = Uri.EscapeDataString(file.Id);
        string url = file.MimeType == GoogleDocMime
            ? $"{ApiBase}/{id}/export?mimeType={Uri.EscapeDataString(DocxMime)}&key={DriveConfig.ApiKey}"
            : $"{ApiBase}/{id}?alt=media&supportsAllDrives=true&key={DriveConfig.ApiKey}";

        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        await EnsureSuccessAsync(response, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;

        string detail = string.Empty;
        try
        {
            string body = await response.Content.ReadAsStringAsync(ct);
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
                detail = msg.GetString() ?? string.Empty;
        }
        catch
        {
            // Not JSON; use the status code only.
        }

        string hint = response.StatusCode switch
        {
            HttpStatusCode.NotFound => "Papka yoki fayl topilmadi. Papka \"Anyone with the link\" qilib ulashilganini tekshiring.",
            HttpStatusCode.Forbidden => "Ruxsat yo'q. API kalit va papka ulashilganini tekshiring.",
            HttpStatusCode.BadRequest => "So'rov noto'g'ri (API kalit yoki papka ID xato bo'lishi mumkin).",
            _ => $"Google Drive xatosi ({(int)response.StatusCode})."
        };

        throw new DriveException(string.IsNullOrWhiteSpace(detail) ? hint : $"{hint}\n{detail}");
    }
}
