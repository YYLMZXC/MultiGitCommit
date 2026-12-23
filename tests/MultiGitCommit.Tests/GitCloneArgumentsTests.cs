using Xunit;

namespace MultiGitCommit.Tests;

public sealed class GitCloneArgumentsTests
{
    [Fact]
    public void BuildOptions_Defaults_Only_Clone_And_Progress()
        => Assert.Equal("clone --progress ", GitCloneArguments.BuildOptions(null, recursive: false, shallow: false));

    [Fact]
    public void BuildOptions_Includes_All_Flags_In_Order()
        => Assert.Equal("clone --branch dev --recursive --depth 1 --progress ",
            GitCloneArguments.BuildOptions(" dev ", recursive: true, shallow: true));

    [Fact]
    public void Build_Quotes_Url_And_Target_Dir()
        => Assert.Equal("clone --progress \"https://github.com/u/r.git\" \"D:\\repo dir\\r\"",
            GitCloneArguments.Build(null, false, false, "https://github.com/u/r.git", "D:\\repo dir\\r"));
}

public sealed class GitStatusTextTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData(" M a.txt\n", 1)]
    [InlineData(" M a.txt\n?? b.txt\n", 2)]
    public void CountChanged_Counts_NonEmpty_Lines(string? porcelain, int expected)
        => Assert.Equal(expected, GitStatusText.CountChanged(porcelain));
}
