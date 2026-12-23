using Xunit;

namespace MultiGitCommit.Tests;

public sealed class RemoteUrlPolicyTests
{
    private readonly RemoteUrlPolicy _policy = new();

    [Fact]
    public void Normalize_Trims_Quotes_And_Trailing_Punctuation()
    {
        Assert.Equal("https://gitee.com/u/r.git",
            _policy.Normalize("  \"https://gitee.com/u/r.git\"  ", rejectEmbeddedCredentials: false, out _));
        Assert.Equal("https://gitee.com/u/r.git",
            _policy.Normalize("https://gitee.com/u/r.git；", rejectEmbeddedCredentials: false, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_Empty_Returns_Null(string? raw)
    {
        string? url = _policy.Normalize(raw, rejectEmbeddedCredentials: false, out string error);

        Assert.Null(url);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Normalize_Rejects_Masked_Placeholder()
    {
        string? url = _policy.Normalize("https://user:***@github.com/u/r.git", rejectEmbeddedCredentials: false, out string error);

        Assert.Null(url);
        Assert.Contains("***", error);
    }

    [Fact]
    public void Normalize_Embedded_Credentials_Only_Rejected_When_Requested()
    {
        const string raw = "https://user:token@github.com/u/r.git";

        string? lenient = _policy.Normalize(raw, rejectEmbeddedCredentials: false, out _);
        Assert.Equal(raw, lenient);

        string? strict = _policy.Normalize(raw, rejectEmbeddedCredentials: true, out string error);
        Assert.Null(strict);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Normalize_Ssh_Url_Is_Not_Treated_As_Embedded_Credentials()
    {
        const string raw = "git@github.com:u/r.git";

        string? strict = _policy.Normalize(raw, rejectEmbeddedCredentials: true, out string error);
        Assert.Empty(error);
        Assert.Equal(raw, strict);
    }

    [Fact]
    public void NormalizeAll_Deduplicates_And_Fails_Whole_Batch_On_Invalid_Entry()
    {
        IReadOnlyList<string> ok = _policy.NormalizeAll(
            new[] { " https://gitee.com/u/r.git ", "https://gitee.com/u/r.git", "git@github.com:u/r.git" },
            rejectEmbeddedCredentials: false, out string error);

        Assert.Empty(error);
        Assert.Equal(2, ok.Count);

        IReadOnlyList<string> bad = _policy.NormalizeAll(
            new[] { "https://gitee.com/u/r.git", "  " },
            rejectEmbeddedCredentials: false, out string batchError);

        Assert.Empty(bad);
        Assert.NotEmpty(batchError);
    }

    [Fact]
    public void Add_Rejects_Duplicates_And_Respects_Upper_Limit()
    {
        var config = new ProjectConfig();
        RemoteUrlChange first = _policy.Add(config, "https://gitee.com/u/r.git");
        Assert.True(first.Changed);

        RemoteUrlChange duplicate = _policy.Add(config, "https://gitee.com/u/r.git");
        Assert.False(duplicate.Changed);
        Assert.Single(config.RemoteUrls);

        config.RemoteUrls.Clear();
        for (int i = 0; i < RemoteUrlPolicy.MaxRemoteCount; i++)
            Assert.True(_policy.Add(config, $"https://example.com/u/r{i}.git").Changed);

        RemoteUrlChange overflow = _policy.Add(config, "https://example.com/u/extra.git");
        Assert.False(overflow.Changed);
        Assert.Equal(RemoteUrlPolicy.MaxRemoteCount, config.RemoteUrls.Count);
    }

    [Fact]
    public void Replace_Reports_Previous_Url_And_Rejects_Out_Of_Range()
    {
        var config = new ProjectConfig { RemoteUrls = { "https://gitee.com/u/r.git" } };

        RemoteUrlChange change = _policy.Replace(config, 0, "https://github.com/u/r.git");
        Assert.True(change.Changed);
        Assert.Equal("https://github.com/u/r.git", change.Url);
        Assert.Equal("https://gitee.com/u/r.git", change.PreviousUrl);

        RemoteUrlChange invalid = _policy.Replace(config, 5, "https://github.com/u/r.git");
        Assert.False(invalid.Changed);
        Assert.NotEmpty(invalid.Message);
    }
}
