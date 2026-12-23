using System.Text;
using System.Text.Json;
using Xunit;

namespace MultiGitCommit.Tests;

public sealed class AtomicFileTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "mgc-atomic-" + Guid.NewGuid().ToString("N"));

    public AtomicFileTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (Exception) { }
    }

    [Fact]
    public void WriteAllText_Writes_Content_And_Leaves_No_Temp_Files()
    {
        string path = Path.Combine(_dir, "settings.json");

        AtomicFile.WriteAllText(path, "{\"a\":1}", new UTF8Encoding(false));

        Assert.Equal("{\"a\":1}", File.ReadAllText(path, Encoding.UTF8));
        Assert.DoesNotContain(Directory.GetFiles(_dir), f => !f.EndsWith("settings.json", StringComparison.Ordinal));
    }

    [Fact]
    public void WriteAllText_Overwrites_Existing_File()
    {
        string path = Path.Combine(_dir, "config.json");

        AtomicFile.WriteAllText(path, "old", new UTF8Encoding(false));
        AtomicFile.WriteAllText(path, "new", new UTF8Encoding(false));

        Assert.Equal("new", File.ReadAllText(path));
    }

    [Fact]
    public void WriteAllBytes_Writes_Exact_Bytes()
    {
        string path = Path.Combine(_dir, "credential.key");
        byte[] key = { 1, 2, 3, 4, 5 };

        AtomicFile.WriteAllBytes(path, key);

        Assert.Equal(key, File.ReadAllBytes(path));
    }

    [Fact]
    public async Task Concurrent_Writers_Never_Leave_A_Corrupt_File()
    {
        string path = Path.Combine(_dir, "multigitcommit.config.json");
        string[] payloads = Enumerable.Range(0, 8)
            .Select(i => JsonSerializer.Serialize(new
            {
                Writer = i,
                Padding = new string((char)('a' + i), 4096)
            }))
            .ToArray();

        Task[] tasks = payloads.Select(payload => Task.Run(() =>
        {
            for (int i = 0; i < 20; i++)
                AtomicFile.WriteAllText(path, payload, new UTF8Encoding(false));
        })).ToArray();

        await Task.WhenAll(tasks);

        string final = File.ReadAllText(path, Encoding.UTF8);
        Assert.Contains(final, payloads);
        using JsonDocument doc = JsonDocument.Parse(final);
        Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
    }

    [Fact]
    public void Concurrent_Writers_Through_ProjectConfigStore_Keep_Valid_Json()
    {
        var store = new ProjectConfigStore();
        ProjectConfig config = store.Load(_dir);
        config.RemoteUrls.AddRange(new[] { "https://gitee.com/u/r.git", "https://github.com/u/r.git" });

        Parallel.For(0, 32, _ => store.Save(config));

        ProjectConfig reloaded = store.Load(_dir);
        Assert.Equal(new[] { "https://gitee.com/u/r.git", "https://github.com/u/r.git" }, reloaded.RemoteUrls);
    }
}
