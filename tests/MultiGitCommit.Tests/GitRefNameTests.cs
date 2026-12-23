using Xunit;

namespace MultiGitCommit.Tests;

public sealed class GitRefNameTests
{
    [Theory]
    [InlineData("main", true)]
    [InlineData("feature/foo-1", true)]
    [InlineData("release/v1.2.3", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("has space", false)]
    [InlineData("-leading-dash", false)]
    [InlineData("/leading-slash", false)]
    [InlineData("trailing-slash/", false)]
    [InlineData("trailing-dot.", false)]
    [InlineData("a..b", false)]
    [InlineData("a//b", false)]
    [InlineData("a@{b", false)]
    [InlineData("a~b", false)]
    [InlineData("a^b", false)]
    [InlineData("a:b", false)]
    [InlineData("a?b", false)]
    [InlineData("a*b", false)]
    [InlineData("a[b", false)]
    [InlineData("a\\b", false)]
    public void IsValidBranchName_Follows_Git_Ref_Rules(string name, bool expected)
        => Assert.Equal(expected, GitRefName.IsValidBranchName(name));
}
