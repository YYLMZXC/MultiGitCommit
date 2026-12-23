using Xunit;

namespace MultiGitCommit.Tests;

public sealed class GitCredentialsTests
{
    [Theory]
    [InlineData("https://gitee.com/u/r.git", "gitee.com")]
    [InlineData("https://user:token@GitHub.com:443/u/r.git", "github.com")]
    [InlineData("git@github.com:u/r.git", "github.com")]
    [InlineData("  \"https://cnb.cool/u/r.git\"  ", "cnb.cool")]
    [InlineData("gitee.com", "gitee.com")]
    public void GetHost_Extracts_Lowercase_Host(string url, string expected)
        => Assert.Equal(expected, GitCredentials.GetHost(url));

    [Theory]
    [InlineData("https://github.com/u/r.git", true)]
    [InlineData("http://github.com/u/r.git", true)]
    [InlineData("https://u:t@github.com/u/r.git", false)]
    [InlineData("git@github.com:u/r.git", false)]
    [InlineData("", false)]
    public void NeedsCredential_Only_For_Http_Without_UserInfo(string url, bool expected)
        => Assert.Equal(expected, GitCredentials.NeedsCredential(url));

    [Fact]
    public void Apply_Injects_UrlEncoded_Credentials()
    {
        var cred = new GitCredential { Host = "github.com", Username = "user", Token = "t@k" };

        string applied = GitCredentials.Apply("https://github.com/u/r.git", cred);

        Assert.Equal("https://user:t%40k@github.com/u/r.git", applied);
    }

    [Fact]
    public void Mask_Hides_Secret_But_Keeps_Username()
    {
        string masked = GitCredentials.Mask("https://user:secret@github.com/u/r.git");

        Assert.Equal("https://user:***@github.com/u/r.git", masked);
    }

    [Fact]
    public void MaskText_Hides_Secrets_Inside_Arbitrary_Text()
    {
        const string text = "fatal: unable to access 'https://user:s3cr3t@github.com/u/r.git/': timeout";

        string masked = GitCredentials.MaskText(text);

        Assert.DoesNotContain("s3cr3t", masked);
        Assert.Contains("https://user:***@github.com/u/r.git/", masked);
    }

    [Fact]
    public void Find_Matches_By_Host_Ignoring_Case()
    {
        var credentials = new[]
        {
            new GitCredential { Host = "GitHub.com", Username = "a", Token = "x" },
            new GitCredential { Host = "gitee.com", Username = "b", Token = "y" }
        };

        GitCredential? found = GitCredentials.Find("https://github.com/u/r.git", credentials);

        Assert.NotNull(found);
        Assert.Equal("a", found!.Username);
    }
}
