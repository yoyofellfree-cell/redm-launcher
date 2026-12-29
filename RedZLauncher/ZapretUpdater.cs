using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace RedZLauncher;

internal static class ZapretUpdater
{
    private class TimeoutWebClient : WebClient
    {
        private readonly int timeout;
        public TimeoutWebClient(int timeoutMs)
        {
            timeout = timeoutMs;
            Headers[HttpRequestHeader.UserAgent] = "RedZLauncher/1.0";
            Headers[HttpRequestHeader.CacheControl] = "no-cache";
        }
        protected override WebRequest GetWebRequest(Uri address)
        {
            WebRequest request = base.GetWebRequest(address);
            request.Timeout = timeout;
            if (request is HttpWebRequest http) http.ReadWriteTimeout = timeout;
            return request;
        }
    }

    private const string VersionUrl = "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/version.txt";
    private const string ApiUrl = "https://api.github.com/repos/Flowseal/zapret-discord-youtube/releases/latest";
    private const string ZipUrl = "https://github.com/Flowseal/zapret-discord-youtube/releases/download/{0}/zapret-discord-youtube-{0}.zip";

    public static string LocalVersion(string root)
    {
        string path = Path.Combine(root, "version.txt");
        return File.Exists(path) ? File.ReadAllText(path).Trim() : "0";
    }

    public static string FetchLatestVersion()
    {
        try
        {
            string version = Download(VersionUrl).Trim();
            if (Parse(version) != null) return version;
        }
        catch { }
        string json = Download(ApiUrl);
        Match match = Regex.Match(json, "\\\"tag_name\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"");
        if (!match.Success) throw new Exception("не удалось узнать последнюю версию");
        return match.Groups[1].Value.Trim();
    }

    public static bool IsNewer(string latest, string local)
    {
        Version remote = Parse(latest);
        Version installed = Parse(local);
        if (remote == null) return false;
        return installed == null || remote > installed;
    }

    private static Version Parse(string value)
    {
        Match match = Regex.Match(value ?? "", "^\\d+(\\.\\d+){0,3}");
        if (!match.Success) return null;
        string parsed = match.Value.Contains(".") ? match.Value : match.Value + ".0";
        Version version;
        return Version.TryParse(parsed, out version) ? version : null;
    }

    public static string DownloadRelease(string version)
    {
        string temp = Path.Combine(Path.GetTempPath(), "RedZLauncher_zapret_" + version);
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
        Directory.CreateDirectory(temp);
        string archive = Path.Combine(temp, "zapret.zip");
        using (TimeoutWebClient client = new TimeoutWebClient(120000))
            client.DownloadFile(string.Format(ZipUrl, version), archive);

        string extract = Path.Combine(temp, "x");
        Directory.CreateDirectory(extract);
        ZipFile.ExtractToDirectory(archive, extract);

        string root = new[] { extract }.Concat(Directory.GetDirectories(extract, "*", SearchOption.AllDirectories))
            .FirstOrDefault(IsZapretRoot);
        if (root == null)
            throw new Exception("в архиве не найдены bin\\winws2.exe или bin\\winws.exe");
        if (Directory.GetFiles(root, "general*.bat").Length == 0)
            throw new Exception("в архиве нет стратегий general*.bat");
        if (File.Exists(Path.Combine(root, "bin", "winws2.exe")))
        {
            string lua = Path.Combine(root, "lua");
            string[] required = { "blobs.lua", "zapret-lib.lua", "zapret-antidpi.lua" };
            if (!Directory.Exists(lua) || required.Any(file => !File.Exists(Path.Combine(lua, file))))
                throw new Exception("в архиве версии 2.x отсутствуют обязательные Lua-файлы");
        }
        return root;
    }

    private static bool IsZapretRoot(string path)
    {
        string bin = Path.Combine(path, "bin");
        return File.Exists(Path.Combine(bin, "winws2.exe")) || File.Exists(Path.Combine(bin, "winws.exe"));
    }

    public static void Apply(string newRoot, string targetRoot, string version)
    {
        CopyAll(Path.Combine(newRoot, "bin"), Path.Combine(targetRoot, "bin"));
        CopyAllIfPresent(Path.Combine(newRoot, "lua"), Path.Combine(targetRoot, "lua"));

        string targetLists = Path.Combine(targetRoot, "lists");
        Directory.CreateDirectory(targetLists);
        string sourceLists = Path.Combine(newRoot, "lists");
        if (Directory.Exists(sourceLists))
        {
            foreach (string source in Directory.GetFiles(sourceLists))
            {
                string name = Path.GetFileName(source);
                string destination = Path.Combine(targetLists, name);
                bool userFile = name.EndsWith("-user.txt", StringComparison.OrdinalIgnoreCase);
                bool ipsetAll = name.Equals("ipset-all.txt", StringComparison.OrdinalIgnoreCase);
                bool backup = name.EndsWith(".backup", StringComparison.OrdinalIgnoreCase);
                if (!backup && ((!userFile && !ipsetAll) || !File.Exists(destination)))
                    File.Copy(source, destination, true);
            }
        }

        // Keep local switches/settings if already present, but install new defaults and helper files.
        CopyMissingFiles(Path.Combine(newRoot, "utils"), Path.Combine(targetRoot, "utils"));
        string service = Path.Combine(newRoot, "service.bat");
        if (File.Exists(service)) File.Copy(service, Path.Combine(targetRoot, "service.bat"), true);

        foreach (string oldStrategy in Directory.GetFiles(targetRoot, "general*.bat"))
            File.Delete(oldStrategy);
        foreach (string strategy in Directory.GetFiles(newRoot, "general*.bat"))
            File.Copy(strategy, Path.Combine(targetRoot, Path.GetFileName(strategy)), true);

        File.WriteAllText(Path.Combine(targetRoot, "version.txt"), version, Encoding.UTF8);
    }

    private static void CopyAllIfPresent(string source, string destination)
    {
        if (Directory.Exists(source)) CopyAll(source, destination);
    }

    private static void CopyMissingFiles(string source, string destination)
    {
        if (!Directory.Exists(source)) return;
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
        {
            string target = Path.Combine(destination, Path.GetFileName(file));
            if (!File.Exists(target)) File.Copy(file, target, true);
        }
        foreach (string directory in Directory.GetDirectories(source))
            CopyMissingFiles(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }

    private static void CopyAll(string source, string destination)
    {
        if (!Directory.Exists(source)) return;
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (string directory in Directory.GetDirectories(source))
            CopyAll(directory, Path.Combine(destination, Path.GetFileName(directory)));
    }

    private static string Download(string url)
    {
        using (TimeoutWebClient client = new TimeoutWebClient(15000))
        {
            client.Encoding = Encoding.UTF8;
            return client.DownloadString(url);
        }
    }
}
