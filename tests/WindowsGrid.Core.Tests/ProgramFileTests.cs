using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class ProgramFileTests
{
    [Fact]
    public void Replaces_the_program_and_keeps_the_previous_version()
    {
        using var folder = new TempFolder();
        var program = new ProgramFile(folder["WindowsGrid.exe"]);
        File.WriteAllText(program.Path, "old");
        File.WriteAllText(program.Previous, "older");
        File.WriteAllText(program.Download, "new");

        program.Replace(program.Download);
        Assert.Equal(("new", "old"), (File.ReadAllText(program.Path), File.ReadAllText(program.Previous)));
        Assert.True(program.CleanUp(keepPrevious: true));
        Assert.Equal(["WindowsGrid.exe", "WindowsGrid.exe.old"], folder.Files);
        Assert.True(program.CleanUp(keepPrevious: false));
        Assert.Equal(["WindowsGrid.exe"], folder.Files);
    }

    [Fact]
    public void Can_go_back()
    {
        using var folder = new TempFolder();
        var program = new ProgramFile(folder["WindowsGrid.exe"]);
        File.WriteAllText(program.Path, "old");
        File.WriteAllText(program.Download, "new");
        program.Replace(program.Download);
        program.RollBack();
        Assert.Equal("old", File.ReadAllText(program.Path));
    }

    [Fact]
    public void A_failed_replacement_changes_nothing()
    {
        using var folder = new TempFolder();
        var program = new ProgramFile(folder["WindowsGrid.exe"]);
        File.WriteAllText(program.Path, "old");
        Assert.ThrowsAny<IOException>(() => program.Replace(folder["missing.exe"]));
        Assert.Equal("old", File.ReadAllText(program.Path));
        Assert.Equal(["WindowsGrid.exe"], folder.Files);
    }
}
