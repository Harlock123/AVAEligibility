using System.Runtime.InteropServices;
using Avalonia;

namespace AVAEligibility;

internal static class Program
{
    /// <summary>
    /// Starts the window, opening any files given. With <c>--mcp</c> it opens no window: it serves the Model Context
    /// Protocol for AI agents instead (see <see cref="Mcp.McpCommandLine"/> and Agents/AgentMain). <c>install-desktop</c>
    /// and <c>uninstall-desktop</c> (Linux) put it in the app launcher, or take it out (see <see cref="DesktopEntry"/>).
    /// </summary>
    /// <summary>"1.3.0", from Directory.Build.props's Version.</summary>
    public static string Version =>
        typeof(Program).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "?";

    [STAThread]
    public static int Main(string[] args)
    {
        // --version (or -v): the name and version, and no window. A WinExe has no console of its own on
        // Windows, so it borrows the one it was started from to print.
        if (args is ["--version" or "-v"])
        {
            if (OperatingSystem.IsWindows())
                AttachConsole(-1);
            Console.WriteLine($"AVAEligibility {Version}");
            return 0;
        }
        // Linux: put the program in the app launcher, with its icon (or take it out); no window opens.
        if (DesktopEntry.IsCommand(args)) return DesktopEntry.Run(args[0].ToLowerInvariant(), Console.Out, Console.Error);
        if (Mcp.McpCommandLine.Wanted(args)) return Agents.AgentMain.Run(args);
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .LogToTrace();

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);
}
