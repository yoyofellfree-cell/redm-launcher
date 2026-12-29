using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RedZLauncher;

internal class ZapretManager
{
    public readonly string Root;
    public readonly string SourceRoot;
    private Process proc;

    public string BinDir => Path.Combine(Root, "bin") + Path.DirectorySeparatorChar;
    public string ListsDir => Path.Combine(Root, "lists") + Path.DirectorySeparatorChar;
    public string LuaDir => Path.Combine(Root, "lua") + Path.DirectorySeparatorChar;
    private string Winws2Path => Path.Combine(BinDir, "winws2.exe");
    private string WinwsPath => Path.Combine(BinDir, "winws.exe");
    private string ExecutablePath => File.Exists(Winws2Path) ? Winws2Path : WinwsPath;

    public Strategy Current { get; private set; }
    public bool IsValid => File.Exists(Winws2Path) || File.Exists(WinwsPath);

    public bool IsRunning
    {
        get
        {
            try { return proc != null && !proc.HasExited; }
            catch { return false; }
        }
    }

    public bool ForeignRunning => !IsRunning && (Process.GetProcessesByName("winws").Length > 0 || Process.GetProcessesByName("winws2").Length > 0);

    public ZapretManager(string sourceRoot, Action<string> log)
    {
        SourceRoot = sourceRoot;
        Root = PrepareRoot(sourceRoot, log);
        EnsureUserLists();
    }

    private static string PrepareRoot(string src, Action<string> log)
    {
        if (!src.Any(ch => ch > '\u007f') && src.IndexOf("OneDrive", StringComparison.OrdinalIgnoreCase) < 0)
            return src;

        string dst = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RedZLauncher", "zapret");
        log("Путь к лаунчеру содержит кириллицу или OneDrive — zapret копируется в " + dst);
        if (Directory.Exists(dst))
        {
            foreach (string file in Directory.GetFiles(dst, "general*.bat"))
                if (!File.Exists(Path.Combine(src, Path.GetFileName(file))))
                    File.Delete(file);
        }
        CopyDir(src, dst);
        return dst;
    }

    private static void CopyDir(string src, string dst)
    {
        if (!Directory.Exists(src)) return;
        Directory.CreateDirectory(dst);
        foreach (string file in Directory.GetFiles(src))
        {
            string target = Path.Combine(dst, Path.GetFileName(file));
            FileInfo from = new FileInfo(file);
            FileInfo to = new FileInfo(target);
            if (!to.Exists || to.Length != from.Length || to.LastWriteTimeUtc != from.LastWriteTimeUtc)
            {
                try { File.Copy(file, target, true); }
                catch (IOException) { }
            }
        }
        foreach (string dir in Directory.GetDirectories(src))
            CopyDir(dir, Path.Combine(dst, Path.GetFileName(dir)));
    }

    private void EnsureUserLists()
    {
        WriteIfMissing("ipset-exclude-user.txt", "203.0.113.113/32\r\n");
        WriteIfMissing("list-general-user.txt", "# Never leave this file empty\r\ndomain.example.abc\r\n");
        WriteIfMissing("list-exclude-user.txt", "domain.example.abc\r\n");
    }

    private void WriteIfMissing(string name, string content)
    {
        string path = Path.Combine(ListsDir, name);
        if (!File.Exists(path) && Directory.Exists(ListsDir))
            File.WriteAllText(path, content);
    }

    public List<Strategy> LoadStrategies()
    {
        List<Strategy> result = new List<Strategy>();
        if (!Directory.Exists(Root)) return result;
        foreach (string path in Directory.GetFiles(Root, "general*.bat"))
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            string args = ExtractArgs(text);
            if (!string.IsNullOrWhiteSpace(args))
            {
                result.Add(new Strategy
                {
                    Name = Path.GetFileNameWithoutExtension(path),
                    Args = args,
                    NotRecommended = text.IndexOf("NOT RECOMMENDED", StringComparison.OrdinalIgnoreCase) >= 0
                });
            }
        }
        return result.OrderBy(s => Regex.Replace(s.Name, "\\d+", m => m.Value.PadLeft(4, '0')), StringComparer.OrdinalIgnoreCase).ToList();
    }

    private string ExtractArgs(string text)
    {
        string[] lines = (text ?? "").Replace("\r", "").Split('\n');
        StringBuilder args = new StringBuilder();
        bool started = false;
        bool completed = false;

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (!started)
            {
                Match exe = Regex.Match(line, "winws2?\\.exe\\\"", RegexOptions.IgnoreCase);
                if (!exe.Success) continue;
                started = true;
                line = line.Substring(exe.Index + exe.Length).Trim();
            }

            if (!started || line.Length == 0) continue; // blank lines are ignored like FOR /F in service.bat
            if (line.StartsWith("::", StringComparison.Ordinal) || line.StartsWith("rem ", StringComparison.OrdinalIgnoreCase))
                continue;

            bool more = line.EndsWith("^", StringComparison.Ordinal);
            if (more) line = line.Substring(0, line.Length - 1).TrimEnd();
            if (line.Length > 0) args.Append(line).Append(' ');
            if (!more)
            {
                completed = true;
                break;
            }
        }

        if (!started || !completed) return null;

        string gameTcp, gameUdp;
        GetGameFilterPorts(out gameTcp, out gameUdp);
        string youtubeOptions, youtubeProfile;
        GetYoutubeWsArguments(out youtubeOptions, out youtubeProfile);

        string lua = LuaDir;
        string expanded = args.ToString();
        expanded = ReplaceIgnoreCase(expanded, "%BIN%", BinDir);
        expanded = ReplaceIgnoreCase(expanded, "%LISTS%", ListsDir);
        expanded = ReplaceIgnoreCase(expanded, "%LUA%", lua);
        expanded = ReplaceIgnoreCase(expanded, "%GameFilterTCP%", gameTcp);
        expanded = ReplaceIgnoreCase(expanded, "%GameFilterUDP%", gameUdp);
        expanded = ReplaceIgnoreCase(expanded, "%GameFilter%", (gameTcp == "12" ? gameUdp : gameTcp));
        expanded = ReplaceIgnoreCase(expanded, "%YoutubeWSOptions%", youtubeOptions);
        expanded = ReplaceIgnoreCase(expanded, "%YoutubeWSProfile%", youtubeProfile);
        return expanded.Trim();
    }

    private static string ReplaceIgnoreCase(string value, string oldValue, string newValue)
    {
        return Regex.Replace(value, Regex.Escape(oldValue), _ => newValue ?? "", RegexOptions.IgnoreCase);
    }

    private void GetGameFilterPorts(out string tcp, out string udp)
    {
        // zapret 2.x uses the sentinel port 12 when the optional game filter is disabled.
        // Keep the old 1.x launch behavior for legacy winws.exe packages.
        string disabledPort = File.Exists(Winws2Path) ? "12" : "1024-65535";
        tcp = disabledPort;
        udp = disabledPort;
        string path = Path.Combine(Root, "utils", "game_filter.enabled");
        if (!File.Exists(path)) return;

        string mode = "disabled";
        string tcpRange = "1024-65535";
        string udpRange = "1024-65535";
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            int eq = line.IndexOf('=');
            string key = eq >= 0 ? line.Substring(0, eq).Trim() : line;
            string val = eq >= 0 ? line.Substring(eq + 1).Trim() : "";
            if (key.Equals("mode", StringComparison.OrdinalIgnoreCase)) mode = val;
            else if (key.Equals("all", StringComparison.OrdinalIgnoreCase)) mode = "all";
            else if (key.Equals("tcp", StringComparison.OrdinalIgnoreCase) && val.Length > 0) tcpRange = val;
            else if (key.Equals("udp", StringComparison.OrdinalIgnoreCase) && val.Length > 0) udpRange = val;
        }

        if (!ValidPortRanges(tcpRange)) tcpRange = "1024-65535";
        if (!ValidPortRanges(udpRange)) udpRange = "1024-65535";
        if (mode.Equals("all", StringComparison.OrdinalIgnoreCase)) { tcp = tcpRange; udp = udpRange; }
        else if (mode.Equals("tcp", StringComparison.OrdinalIgnoreCase)) { tcp = tcpRange; udp = disabledPort; }
        else if (mode.Equals("udp", StringComparison.OrdinalIgnoreCase)) { tcp = disabledPort; udp = udpRange; }
    }

    private static bool ValidPortRanges(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        foreach (string part in value.Split(','))
        {
            Match m = Regex.Match(part.Trim(), "^([1-9][0-9]*)(?:-([1-9][0-9]*))?$");
            if (!m.Success) return false;
            int first, last;
            if (!int.TryParse(m.Groups[1].Value, out first)) return false;
            if (!int.TryParse(m.Groups[2].Success ? m.Groups[2].Value : m.Groups[1].Value, out last)) return false;
            if (first > 65535 || last > 65535 || first > last) return false;
        }
        return true;
    }

    private void GetYoutubeWsArguments(out string options, out string profile)
    {
        options = "";
        profile = "";
        string mode = "ws-disorder";
        string path = Path.Combine(Root, "utils", "youtube_ws.enabled");
        if (File.Exists(path))
        {
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.StartsWith("mode=", StringComparison.OrdinalIgnoreCase))
                    mode = line.Substring(5).Trim();
            }
        }

        string actions = "";
        string extra = "";
        if (mode.Equals("disabled", StringComparison.OrdinalIgnoreCase)) return;
        if (mode.Equals("ws-fake", StringComparison.OrdinalIgnoreCase))
        {
            actions = "--lua-desync=fake:blob=gz:tcp_seq=-10000:tcp_ack=-66000:ip_id=zero:repeats=5 --lua-desync=multidisorder:pos=1,midsld:ip_id=zero";
            extra = " --blob=gz:0x00000000";
        }
        else if (mode.Equals("ws-disorder2", StringComparison.OrdinalIgnoreCase))
            actions = "--lua-desync=multidisorder:pos=1,sld+2,midsld+2,endhost-3:ip_id=zero";
        else
            actions = "--lua-desync=multidisorder:pos=1,midsld-1:ip_id=zero";

        string lua = LuaDir;
        options = "--wf-tcp-empty=1 --ipcache-hostname=1 --lua-init=@\"" + Path.Combine(lua, "wssize-compensate.lua") + "\" --lua-init=@\"" + Path.Combine(lua, "wssize-retry.lua") + "\"" + extra;
        profile = "--name=GooglevideoWS --filter-tcp=443 --hostlist-domains=googlevideo.com --payload=all --in-range=-s1 --lua-desync=wssize_first_retry --lua-desync=wssize_compensate --in-range=x --lua-desync=wssize:wsize=1:scale=1 --payload=tls_client_hello " + actions + " --new";
    }

    public void Start(Strategy s)
    {
        Stop();
        KillForeign();
        EnableTcpTimestamps();
        string executable = ExecutablePath;
        if (!File.Exists(executable)) throw new Exception("Не найден winws2.exe или winws.exe в zapret\\bin.");

        ProcessStartInfo info = new ProcessStartInfo(executable, s.Args)
        {
            WorkingDirectory = BinDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        proc = Process.Start(info);
        if (proc == null) throw new Exception("Не удалось запустить " + Path.GetFileName(executable) + ".");
        KillOnExitJob.Add(proc);
        proc.OutputDataReceived += (sender, e) => { };
        proc.ErrorDataReceived += (sender, e) => { };
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        Current = s;
        Thread.Sleep(1500);
        if (!IsRunning)
        {
            Current = null;
            throw new Exception(Path.GetFileName(executable) + " завершился сразу после запуска (код " + SafeExitCode() + "). Возможно, файлы zapret удалены антивирусом или не найдены Lua-файлы.");
        }
    }

    private int SafeExitCode()
    {
        try { return proc.ExitCode; }
        catch { return -1; }
    }

    public void Stop()
    {
        if (proc != null)
        {
            try
            {
                if (!proc.HasExited) { proc.Kill(); proc.WaitForExit(3000); }
            }
            catch { }
            proc.Dispose();
            proc = null;
        }
        Current = null;
    }

    private static int KillByName(string name, List<string> stopped)
    {
        int count = 0;
        foreach (Process process in Process.GetProcessesByName(name))
        {
            try
            {
                process.Kill();
                process.WaitForExit(3000);
                count++;
                if (!stopped.Contains(name)) stopped.Add(name);
            }
            catch { }
        }
        return count;
    }

    public static List<string> KillForeign()
    {
        List<string> result = new List<string>();
        RunHidden("sc", "stop zapret");
        KillByName("winws", result);
        KillByName("winws2", result);
        return result;
    }

    public static List<string> FindConflicts()
    {
        string[] names = { "goodbyedpi", "winws", "winws2", "zapret" };
        List<string> result = new List<string>();
        foreach (Process process in Process.GetProcesses())
        {
            string name = process.ProcessName.ToLowerInvariant();
            if (names.Any(x => name.Contains(x)) && !result.Contains(process.ProcessName))
                result.Add(process.ProcessName);
        }
        return result;
    }

    public static void StopDriver()
    {
        RunHidden("sc", "stop WinDivert");
        Thread.Sleep(500);
    }

    public List<string> RemoveFromSystem()
    {
        List<string> result = new List<string>();
        Stop();
        List<string> names = new List<string>();
        int count = KillByName("winws", names) + KillByName("winws2", names);
        if (count > 0) result.Add("остановлено процессов winws/winws2: " + count);

        string[] services = { "zapret", "WinDivert", "WinDivert14" };
        foreach (string service in services)
        {
            if (RunHidden("sc", "query " + service) == 0)
            {
                RunHidden("sc", "stop " + service);
                Thread.Sleep(500);
                result.Add(RunHidden("sc", "delete " + service) == 0 ? "удалена служба " + service : "служба " + service + " будет удалена после перезагрузки");
            }
        }

        string copy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "RedZLauncher", "zapret");
        if (!string.Equals(copy, Root, StringComparison.OrdinalIgnoreCase) && Directory.Exists(copy))
        {
            try { Directory.Delete(copy, true); result.Add("удалена копия " + copy); }
            catch { result.Add("не удалось удалить " + copy + " (файлы заняты — удалятся после перезагрузки)"); }
        }
        return result;
    }

    private static void EnableTcpTimestamps()
    {
        RunHidden("netsh", "interface tcp set global timestamps=enabled");
    }

    private static int RunHidden(string file, string args)
    {
        try
        {
            ProcessStartInfo info = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            using (Process process = Process.Start(info))
            {
                process.StandardOutput.ReadToEnd();
                process.WaitForExit(5000);
                return process.HasExited ? process.ExitCode : -1;
            }
        }
        catch { return -1; }
    }
}
