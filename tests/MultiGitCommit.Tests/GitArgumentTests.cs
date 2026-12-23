using Xunit;

namespace MultiGitCommit.Tests;

/// <summary>命令行参数转义：路径含空格 / 引号 / 结尾反斜杠时必须能原样还原。</summary>
public sealed class GitArgumentTests
{
    [Theory]
    [InlineData("", "\"\"")]
    [InlineData("a.txt", "\"a.txt\"")]
    [InlineData("dir with space/a.txt", "\"dir with space/a.txt\"")]
    [InlineData("中文 路径.txt", "\"中文 路径.txt\"")]
    [InlineData("a\"b.txt", "\"a\\\"b.txt\"")]
    [InlineData("a\\", "\"a\\\\\"")]
    [InlineData("a\\\"b", "\"a\\\\\\\"b\"")]
    public void Quote_Escapes_Windows_Argument_Rules(string input, string expected)
        => Assert.Equal(expected, GitArgument.Quote(input));
}
