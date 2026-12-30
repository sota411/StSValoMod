using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using StSValoMod.StSValoModCode.Core;
using Xunit;

public class AutoUpdateTests
{
    [Theory]
    [InlineData("v0.1.9", true, true)]
    [InlineData("v0.1.10", true, false)]
    [InlineData("v0.1.11", true, false)]
    [InlineData("v0.1.9", false, false)]
    public async Task OnlyVerifiedNewerBuildIsStaged(string current, bool valid, bool expected)
    {
        var game = Directory.CreateTempSubdirectory("valo test ");
        try
        {
            var target = game.CreateSubdirectory("mods/StSValoMod");
            File.WriteAllText(Path.Combine(target.FullName, "StSValoMod.json"), Manifest(current));
            var handler = new Release(valid);
            using var http = new HttpClient(handler);
            var pending = AutoUpdate.StageAsync(http, target.FullName);
            if (!valid)
                await Assert.ThrowsAsync<InvalidDataException>(() => pending);
            else
                Assert.Equal(expected, await pending);
            Assert.Equal(current == "v0.1.9" ? 2 : 1, handler.Requests);
            Assert.Equal(Manifest(current), File.ReadAllText(Path.Combine(target.FullName, "StSValoMod.json")));
            Assert.Equal(expected, File.Exists(Path.Combine(game.FullName, ".StSValoMod-update", "StSValoMod.dll")));
        }
        finally { game.Delete(true); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitsForExitAndRollsBackOnFailure(bool fail)
    {
        var game = Directory.CreateTempSubdirectory("valo swap ");
        try
        {
            var target = game.CreateSubdirectory("mods/StSValoMod").FullName;
            File.WriteAllText(Path.Combine(target, ".auto-update"), "");
            string[] files = ["StSValoMod.pck", "StSValoMod.dll", "StSValoMod.json"];
            foreach (var file in files) File.WriteAllText(Path.Combine(target, file), Manifest("v0.1.9"));
            using var http = new HttpClient(new Release(true));
            Assert.True(await AutoUpdate.StageAsync(http, target));
            if (fail) File.Delete(Path.Combine(game.FullName, ".StSValoMod-update", "StSValoMod.dll"));

            using var parent = Process.Start(OperatingSystem.IsWindows()
                ? new ProcessStartInfo("powershell.exe", "-NoProfile -Command Start-Sleep 15")
                : new ProcessStartInfo("/bin/sleep", "15"))!;
            using var helper = Process.Start(AutoUpdate.ApplyCommand(game.FullName, parent.Id))!;
            try
            {
                Assert.False(helper.WaitForExit(1200));
                Assert.Equal(Manifest("v0.1.9"), File.ReadAllText(Path.Combine(target, files[0])));
            }
            finally { parent.Kill(); }
            Assert.True(helper.WaitForExit(10000));
            Assert.Equal(!fail, helper.ExitCode == 0);
            foreach (var file in files)
                Assert.Equal(Manifest(fail ? "v0.1.9" : "v0.1.10"), File.ReadAllText(Path.Combine(target, file)));
        }
        finally { game.Delete(true); }
    }

    private static string Manifest(string version) => JsonSerializer.Serialize(new { id = "StSValoMod", version });

    private sealed class Release(bool valid) : HttpMessageHandler
    {
        public int Requests;
        private readonly byte[] _zip = Package();

        private static byte[] Package()
        {
            using var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
                foreach (var ext in new[] { "dll", "pck", "json" })
                {
                    using var entry = new StreamWriter(zip.CreateEntry($"StSValoMod/StSValoMod.{ext}").Open());
                    entry.Write(Manifest("v0.1.10"));
                }
            return stream.ToArray();
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests++;
            var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(valid ? _zip : []));
            var release = new { tag_name = "v0.1.10", assets = new[] { new { name = "StSValoMod.zip", digest } } };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = request.RequestUri!.Host == "api.github.com"
                    ? new StringContent(JsonSerializer.Serialize(release))
                    : new ByteArrayContent(_zip)
            });
        }
    }
}
