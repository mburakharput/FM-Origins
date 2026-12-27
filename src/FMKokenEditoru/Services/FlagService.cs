using Avalonia.Media.Imaging;

namespace FMKokenEditoru.Services;

/// <summary>
/// Loads real country flag PNGs with permanent local disk caching (%LOCALAPPDATA%\FM Koken Editoru\flags).
/// Falls back cleanly to ISO 3-letter codes if offline.
/// </summary>
public sealed class FlagService
{
    private readonly string _cacheDir;
    private readonly HttpClient _http;
    private readonly Dictionary<string, Bitmap?> _memoryCache = new(StringComparer.OrdinalIgnoreCase);

    public FlagService(string? cacheDir = null, HttpClient? httpClient = null)
    {
        _cacheDir = cacheDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FM Koken Editoru",
            "flags");
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
    }

    public string? GetCachedFlagPath(string? countryName)
    {
        var iso2 = Countries.Iso2Code(countryName);
        if (string.IsNullOrEmpty(iso2))
            return null;
        var path = Path.Combine(_cacheDir, $"{iso2}.png");
        return File.Exists(path) ? path : null;
    }

    public Bitmap? TryLoadCachedFlag(string? countryName)
    {
        var iso2 = Countries.Iso2Code(countryName);
        if (string.IsNullOrEmpty(iso2))
            return null;
        if (_memoryCache.TryGetValue(iso2, out var mem))
            return mem;

        var path = Path.Combine(_cacheDir, $"{iso2}.png");
        if (!File.Exists(path))
            return null;

        try
        {
            using var fs = File.OpenRead(path);
            var bmp = new Bitmap(fs);
            _memoryCache[iso2] = bmp;
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public async Task<Bitmap?> GetOrFetchFlagAsync(string? countryName, CancellationToken ct = default)
    {
        var cached = TryLoadCachedFlag(countryName);
        if (cached is not null)
            return cached;

        var iso2 = Countries.Iso2Code(countryName);
        if (string.IsNullOrEmpty(iso2))
            return null;

        try
        {
            var url = $"https://flagcdn.com/w40/{iso2}.png";
            var bytes = await _http.GetByteArrayAsync(url, ct);
            if (bytes.Length < 64)
                return null;

            Directory.CreateDirectory(_cacheDir);
            var path = Path.Combine(_cacheDir, $"{iso2}.png");
            await File.WriteAllBytesAsync(path, bytes, ct);

            using var ms = new MemoryStream(bytes);
            var bmp = new Bitmap(ms);
            _memoryCache[iso2] = bmp;
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
