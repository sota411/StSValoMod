using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace StSValoMod.StSValoModCode.Core;

internal static class AutoUpdate
{
    private const string Pending = ".StSValoMod-update";
    private const string Repo = "sota411/StSValoMod";

    internal static async Task CheckAsync(Action<string> log)
    {
        var target = Path.GetDirectoryName(typeof(AutoUpdate).Assembly.Location);
        if (target == null || !File.Exists(Path.Combine(target, ".auto-update"))) return;
        if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()) return;
        var game = Path.GetFullPath(Path.Combine(target, "../.."));
        if (target != Path.Combine(game, "mods", "StSValoMod")) return;

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("StSValoMod");
        if (!await StageAsync(http, target)) return;
        using var helper = Process.Start(ApplyCommand(game, Environment.ProcessId));
        log("Update staged. It will be installed after the game exits.");
    }

    private static string VersionOf(string directory)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "StSValoMod.json")));
        if (json.RootElement.GetProperty("id").GetString() != "StSValoMod")
            throw new InvalidDataException("Unexpected mod ID");
        return json.RootElement.GetProperty("version").GetString()!;
    }

    internal static async Task<bool> StageAsync(HttpClient http, string target)
    {
        var current = VersionOf(target);
        using var release = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
        var root = release.RootElement;
        var tag = root.GetProperty("tag_name").GetString()!;
        var version = Version.Parse(tag[1..]);
        if (tag != $"v{version}" || version <= Version.Parse(current[1..])) return false;

        var asset = root.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == "StSValoMod.zip");
        var digest = asset.GetProperty("digest").GetString();
        var stage = Directory.CreateDirectory(Path.GetFullPath(Path.Combine(target, "../..", Pending))).FullName;
        using var file = new FileStream(Path.Combine(stage, "release.zip"), FileMode.Create,
            FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.DeleteOnClose);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        using var stream = await http.GetStreamAsync($"https://github.com/{Repo}/releases/download/{tag}/StSValoMod.zip", timeout.Token);
        await stream.CopyToAsync(file, timeout.Token);
        file.Position = 0;
        if ("sha256:" + Convert.ToHexStringLower(await SHA256.HashDataAsync(file)) != digest)
            throw new InvalidDataException("StSValoMod.zip SHA256 mismatch");

        file.Position = 0;
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        foreach (var name in new[] { "StSValoMod.json", "StSValoMod.dll", "StSValoMod.pck" })
        {
            var entry = zip.GetEntry($"StSValoMod/{name}");
            if (entry == null || entry.Length == 0) throw new InvalidDataException($"Missing {name}");
            entry.ExtractToFile(Path.Combine(stage, name), true);
        }
        if (VersionOf(stage) != tag) throw new InvalidDataException("Release version mismatch");
        File.WriteAllText(Path.Combine(stage, "from"), current);
        return true;
    }

    internal static ProcessStartInfo ApplyCommand(string game, int pid)
    {
        var windows = OperatingSystem.IsWindows();
        var command = new ProcessStartInfo
        {
            FileName = windows ? Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe") : "/usr/bin/python3",
            WorkingDirectory = game,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        command.Environment["VALO_GAME_PID"] = pid.ToString();
        if (windows)
        {
            command.ArgumentList.Add("-NoProfile");
            command.ArgumentList.Add("-NonInteractive");
        }
        else command.ArgumentList.Add("-I");
        command.ArgumentList.Add(windows ? "-Command" : "-c");
        command.ArgumentList.Add(windows ? Windows : Linux);
        return command;
    }

    private const string Linux = """
        import json, os, shutil, subprocess, time
        from pathlib import Path
        while Path('/proc', os.environ['VALO_GAME_PID']).exists():
            time.sleep(1)
        target = Path('mods/StSValoMod')
        stage = Path('.StSValoMod-update')
        if not (target / '.auto-update').is_file() or subprocess.run(['/usr/bin/pgrep', '-x', 'SlayTheSpire2']).returncode != 1:
            raise SystemExit()
        if json.loads((target / 'StSValoMod.json').read_text())['version'] != (stage / 'from').read_text():
            raise SystemExit()
        done = []
        try:
            for ext in ('pck', 'dll', 'json'):
                name = 'StSValoMod.' + ext
                backup = stage / (name + '.bak')
                shutil.copyfile(target / name, backup)
                if subprocess.run(['/usr/bin/pgrep', '-x', 'SlayTheSpire2']).returncode != 1:
                    raise OSError('Game restarted')
                (stage / name).replace(target / name)
                done.append((backup, target / name))
        except OSError:
            for backup, path in reversed(done):
                backup.replace(path)
            raise
        """;

    private const string Windows = """
        $ErrorActionPreference = 'Stop'
        Get-Process -Id $env:VALO_GAME_PID -ErrorAction SilentlyContinue | Wait-Process
        $target = 'mods\StSValoMod'
        $stage = '.StSValoMod-update'
        if (!(Test-Path "$target\.auto-update") -or (Get-Process SlayTheSpire2 -ErrorAction SilentlyContinue)) { exit }
        if ((Get-Content -Raw "$target\StSValoMod.json" | ConvertFrom-Json).version -ne (Get-Content -Raw "$stage\from")) { exit }
        $done = @()
        try {
            foreach ($ext in 'pck','dll','json') {
                $name = "StSValoMod.$ext"
                [IO.File]::Replace("$PWD\$stage\$name", "$PWD\$target\$name", "$PWD\$stage\$name.bak")
                $done += $name
            }
        } catch {
            foreach ($name in $done) { Move-Item -Force "$stage\$name.bak" "$target\$name" }
            throw
        }
        """;
}
