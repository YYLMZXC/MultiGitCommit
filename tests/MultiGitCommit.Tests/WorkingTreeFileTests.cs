using Xunit;

namespace MultiGitCommit.Tests;

public sealed class WorkingTreeFileTests
{
    [Fact]
    public void Parse_Empty_Returns_Empty_List()
    {
        Assert.Empty(WorkingTreeFile.Parse(""));
        Assert.Empty(WorkingTreeFile.Parse(null!));
    }

    [Fact]
    public void Parse_Handles_Unstaged_Untracked_And_Staged()
    {
        // porcelain -z：条目之间用 NUL 分隔，路径不做 C 风格转义
        const string output = " M a.txt\0?? b.txt\0M  c.txt\0";

        List<WorkingTreeFile> files = WorkingTreeFile.Parse(output);

        Assert.Equal(3, files.Count);

        WorkingTreeFile unstaged = files[0];
        Assert.Equal(' ', unstaged.IndexStatus);
        Assert.Equal('M', unstaged.WorkTreeStatus);
        Assert.Equal("a.txt", unstaged.Path);
        Assert.False(unstaged.IsUntracked);
        Assert.False(unstaged.IsStaged);
        Assert.True(unstaged.HasUnstagedChange);
        Assert.Equal('M', unstaged.EffectiveStatus);

        WorkingTreeFile untracked = files[1];
        Assert.True(untracked.IsUntracked);
        Assert.False(untracked.IsStaged);
        Assert.True(untracked.HasUnstagedChange);
        Assert.Equal('?', untracked.EffectiveStatus);

        WorkingTreeFile staged = files[2];
        Assert.True(staged.IsStaged);
        Assert.False(staged.HasUnstagedChange);
        Assert.Equal('M', staged.EffectiveStatus);
    }

    [Fact]
    public void Parse_Rename_Reads_Original_Path_From_Next_Segment()
    {
        // 重命名：R100 new\0old\0（旧路径紧跟在本条目之后）
        const string output = "R  new.txt\0old.txt\0 M after.txt\0";

        List<WorkingTreeFile> files = WorkingTreeFile.Parse(output);

        Assert.Equal(2, files.Count);

        Assert.Equal("new.txt", files[0].Path);
        Assert.Equal("old.txt", files[0].OriginalPath);
        Assert.Equal("old.txt → new.txt", files[0].Display);
        Assert.Equal('R', files[0].EffectiveStatus);

        Assert.Equal("after.txt", files[1].Path);
        Assert.Null(files[1].OriginalPath);
    }

    [Fact]
    public void Parse_Keeps_Chinese_And_Space_Paths_Intact()
    {
        List<WorkingTreeFile> files = WorkingTreeFile.Parse("?? 资料/我的 文件.txt\0");

        Assert.Single(files);
        Assert.Equal("资料/我的 文件.txt", files[0].Path);
    }
}
