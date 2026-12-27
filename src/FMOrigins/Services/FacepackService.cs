using Avalonia.Media.Imaging;

namespace FMOrigins.Services;

/// <summary>
/// Resolves real player face images from local FM26 graphics/facepack folders
/// (e.g., sortitoutsi Cut-Out, DF11, NewGAN) by numeric FM UID filename.
/// </summary>
public sealed class FacepackService
{
    private static readonly string[] Extensions = [".png", ".jpg", ".jpeg", ".webp"];
    private static readonly string[] NamePrefixes = ["face_", "", "iconface_"];
    private string _graphicsDir;
    private readonly Dictionary<string, string?> _lookupCache = new(StringComparer.Ordinal);
    private List<string>? _faceDirs;

    public FacepackService(string? graphicsDir = null, string gameVersion = "FM26")
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        _graphicsDir = graphicsDir ?? Path.Combine(docs, "Sports Interactive", Fm26BridgeService.GameFolderName(gameVersion), "graphics");
    }

    public void SetGameVersion(string gameVersion)
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var next = Path.Combine(docs, "Sports Interactive", Fm26BridgeService.GameFolderName(gameVersion), "graphics");
        if (!string.Equals(_graphicsDir, next, StringComparison.OrdinalIgnoreCase))
        {
            _graphicsDir = next;
            _lookupCache.Clear();
            _faceDirs = null;
        }
    }

    private List<string> GetCandidateFaceDirs()
    {
        if (_faceDirs is not null)
            return _faceDirs;

        var result = new List<string>();
        if (!Directory.Exists(_graphicsDir))
        {
            _faceDirs = result;
            return result;
        }

        // Prioritize folders whose path contains "face" or "portrait" or "cut-out" or "df11" or "sortitoutsi"
        try
        {
            var stack = new Stack<(string Dir, int Depth)>();
            stack.Push((_graphicsDir, 0));
            while (stack.Count > 0)
            {
                var (dir, depth) = stack.Pop();
                var name = Path.GetFileName(dir);
                if (name.Equals("kits", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("FMG Standard Logos", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("logos", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("trophies", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("backgrounds", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (name.Contains("face", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("portrait", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("sortitoutsi", StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(dir);
                }

                if (depth < 4)
                {
                    foreach (var sub in Directory.EnumerateDirectories(dir))
                        stack.Push((sub, depth + 1));
                }
            }
        }
        catch
        {
            // Ignore permission/IO errors on protected folders safely.
        }

        _faceDirs = result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return _faceDirs;
    }

    public string? FindFacePath(string? uid)
    {
        if (string.IsNullOrWhiteSpace(uid) || !uid.All(char.IsAsciiDigit))
            return null;

        if (_lookupCache.TryGetValue(uid, out var cached))
            return cached;

        foreach (var dir in GetCandidateFaceDirs())
        {
            foreach (var prefix in NamePrefixes)
            {
                foreach (var ext in Extensions)
                {
                    var direct = Path.Combine(dir, prefix + uid + ext);
                    if (File.Exists(direct))
                    {
                        _lookupCache[uid] = direct;
                        return direct;
                    }
                }
            }

            // Also check one level deeper (common in megapacks: faces/iconfaces, faces/players)
            try
            {
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    if (Path.GetFileName(sub).Equals("iconfaces", StringComparison.OrdinalIgnoreCase))
                        continue;
                    foreach (var prefix in NamePrefixes)
                    {
                        foreach (var ext in Extensions)
                        {
                            var nested = Path.Combine(sub, prefix + uid + ext);
                            if (File.Exists(nested))
                            {
                                _lookupCache[uid] = nested;
                                return nested;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        _lookupCache[uid] = null;
        return null;
    }

    public Bitmap? LoadFaceBitmap(string? uid)
    {
        var path = FindFacePath(uid);
        if (path is null)
            return null;

        try
        {
            using var fs = File.OpenRead(path);
            return new Bitmap(fs);
        }
        catch
        {
            return null;
        }
    }
}
