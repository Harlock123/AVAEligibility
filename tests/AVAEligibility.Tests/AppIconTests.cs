using Avalonia.Controls;

namespace AVAEligibility.Tests;

/// <summary>The program's icon: on every window, in the program, and the Linux desktop entry (install-desktop).</summary>
public sealed class AppIconTests
{
    [Fact]
    public void Every_window_wears_the_icon() => HeadlessApp.Run(() =>
    {
        // The main window, and a plain Window as every dialog is made: App's style gives each the icon.
        var main = new MainWindow([]);
        main.Show();
        var dialog = new Window();
        dialog.Show();
        HeadlessApp.Settle();
        Assert.NotNull(main.Icon);
        Assert.NotNull(dialog.Icon);
        dialog.Close();
        main.Close();
    });

    [Fact]
    public void The_program_carries_the_picture_for_the_desktop_entry()
    {
        using var png = typeof(DesktopEntry).Assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        var header = new byte[8];
        png.ReadExactly(header);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A }, header);
    }

    [Fact]
    public void The_entry_runs_the_program_with_its_files_and_icon_and_matches_its_window()
    {
        var lines = DesktopEntry.Text("/opt/AVAEligibility/AVAEligibility", "/home/me/.local/share/icons/hicolor/512x512/apps/avaeligibility.png").Split('\n');
        Assert.Equal("[Desktop Entry]", lines[0]);
        Assert.Contains("Name=AVA Eligibility", lines);
        Assert.Contains("Exec=\"/opt/AVAEligibility/AVAEligibility\" %F", lines);
        Assert.Contains("TryExec=/opt/AVAEligibility/AVAEligibility", lines);
        Assert.Contains("Icon=/home/me/.local/share/icons/hicolor/512x512/apps/avaeligibility.png", lines);
        Assert.Contains("MimeType=application/edi-x12;", lines);
        Assert.Contains("StartupWMClass=AVAEligibility", lines);
        Assert.Equal(DesktopEntry.WindowClass, typeof(DesktopEntry).Assembly.GetName().Name);
    }

    [Theory]
    [InlineData("/opt/My Apps/AVAEligibility", "\"/opt/My Apps/AVAEligibility\"")]
    [InlineData("/opt/a\"b/AVAEligibility", "\"/opt/a\\\\\"b/AVAEligibility\"")]
    [InlineData("/opt/$HOME/AVAEligibility", "\"/opt/\\\\$HOME/AVAEligibility\"")]
    [InlineData("/opt/100%/AVAEligibility", "\"/opt/100%%/AVAEligibility\"")]
    public void Exec_quotes_the_path_as_the_spec_says(string path, string expected) =>
        Assert.Equal(expected, DesktopEntry.Quote(path));

    [Fact]
    public void Install_writes_the_entry_and_icon_and_uninstall_takes_them_away()
    {
        var home = Directory.CreateTempSubdirectory();
        try
        {
            var written = DesktopEntry.Install(home.FullName, "/opt/AVAEligibility/AVAEligibility", [1, 2, 3]);
            Assert.Equal([Path.Combine(home.FullName, "applications", "avaeligibility.desktop"),
                          Path.Combine(home.FullName, "icons", "hicolor", "512x512", "apps", "avaeligibility.png")], written);
            Assert.Contains("Icon=" + written[1], File.ReadAllText(written[0]));
            DesktopEntry.Install(home.FullName, "/elsewhere/AVAEligibility", [4]);       // after moving: replaced
            Assert.Contains("TryExec=/elsewhere/AVAEligibility", File.ReadAllText(written[0]));
            Assert.Equal(written, DesktopEntry.Uninstall(home.FullName));
            Assert.Empty(DesktopEntry.Uninstall(home.FullName));
        }
        finally { home.Delete(recursive: true); }
    }

    [Fact]
    public void The_commands_are_recognised_and_the_data_folder_is_xdgs()
    {
        Assert.True(DesktopEntry.IsCommand(["install-desktop"]));
        Assert.True(DesktopEntry.IsCommand(["UNINSTALL-DESKTOP"]));
        Assert.False(DesktopEntry.IsCommand(["--mcp"]));
        Assert.False(DesktopEntry.IsCommand(["clinic-271.x12"]));
        Assert.False(DesktopEntry.IsCommand([]));
        Assert.Equal("/data", DesktopEntry.DataHome("/data", "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome(null, "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome("relative", "/home/me"));
    }
}
