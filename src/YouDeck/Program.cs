using YouDeck.Services;
using YouDeck.UI;

namespace YouDeck;

internal static class Program
{
    private const string MutexName = @"Local\YouDeck_SingleInstance_Mutex";
    private const string ActivateEventName = @"Local\YouDeck_Activate_Event";

    [STAThread]
    private static int Main(string[] args)
    {
        NativeWindowHelper.SetProcessAppUserModelId("YouDeck.Desktop.App");
        ApplicationConfiguration.Initialize();

        if (HasFlag(args, "--self-check"))
        {
            var logPath = GetArgValue(args, "--self-check-log");
            return SelfCheckRunner.Run(logPath);
        }

        var initialUrl = GetArgValue(args, "--url");
        var initialPanel = GetArgValue(args, "--open-panel");
        var captureShotPath = GetArgValue(args, "--capture-shot");

        if (HasFlag(args, "--isolated-showcase") || !string.IsNullOrWhiteSpace(captureShotPath))
        {
            Application.Run(new MainForm(
                activateEvent: null,
                initialUrl: initialUrl,
                initialPanelId: initialPanel,
                captureShotPath: captureShotPath));
            return 0;
        }

        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        using var activateEvent = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, ActivateEventName);

        if (!createdNew)
        {
            activateEvent.Set();
            return 0;
        }

        Application.Run(new MainForm(activateEvent, initialUrl, initialPanel));
        return 0;
    }

    private static bool HasFlag(string[] args, string flag)
    {
        return args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
    }

    private static string? GetArgValue(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }
}
