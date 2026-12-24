using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace JobReviewer.UI.Tests.Infrastructure;

/// <summary>
/// The Angular dev server (<c>ng serve</c>) of <c>JobReviewer.UI</c> listening on a free port.
/// </summary>
public sealed partial class UiServer : IDisposable
{
    private UiServer(Process process) => Process = process;

    public string Url { get; private set; } = "";

    private static TimeSpan StartTimeout { get; } = TimeSpan.FromMinutes(1);

    // From bin/<config>/<tfm> of this project.
    private static string UiProjectFolder { get; } =
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/JobReviewer.UI"));

    private Process Process { get; }

    /// <summary>
    /// Starts the server and waits until it is ready. Its <c>/api</c> requests go to <paramref name="apiUrl"/>.
    /// </summary>
    public static async Task<UiServer> StartAsync(string apiUrl)
    {
        var angularCli = Path.Combine(UiProjectFolder, "node_modules/@angular/cli/bin/ng.js");

        if (!File.Exists(angularCli))
            throw new InvalidOperationException($"Angular CLI not found. Run 'npm ci' in {UiProjectFolder}.");

        var startInfo = new ProcessStartInfo("node", [angularCli, "serve", "--host=127.0.0.1", "--port=0"])
        {
            WorkingDirectory = UiProjectFolder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            Environment = { ["API_URL"] = apiUrl, ["NO_COLOR"] = "1", ["NG_CLI_ANALYTICS"] = "false" },
        };

        var uiServer = new UiServer(new Process { StartInfo = startInfo, EnableRaisingEvents = true });

        try
        {
            uiServer.Url = await uiServer.StartAndReadUrlAsync();
        }
        catch
        {
            uiServer.Dispose();
            throw;
        }

        return uiServer;
    }

    public void Dispose()
    {
        if (!Process.HasExited)
        {
            Process.Kill(entireProcessTree: true);
            Process.WaitForExit();
        }

        Process.Dispose();
    }

    // The server prints "Local: http://127.0.0.1:<port>/" when it is ready.
    [GeneratedRegex(@"Local:\s+(?<url>http://\S+)")]
    private static partial Regex LocalUrl();

    private async Task<string> StartAndReadUrlAsync()
    {
        var output = new StringBuilder();
        var url = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        void ReadLine(object sender, DataReceivedEventArgs line)
        {
            lock (output)
                output.AppendLine(line.Data);

            var match = LocalUrl().Match(line.Data ?? "");

            if (match.Success)
                url.TrySetResult(match.Groups["url"].Value);

            // After a compile error the server keeps running but never prints a URL.
            if (line.Data?.Contains("bundle generation failed", StringComparison.Ordinal) == true)
                url.TrySetException(new InvalidOperationException("The UI does not compile."));
        }

        Process.OutputDataReceived += ReadLine;
        Process.ErrorDataReceived += ReadLine;
        Process.Exited += (_, _) => url.TrySetException(new InvalidOperationException("The process exited."));
        Process.Start();
        Process.BeginOutputReadLine();
        Process.BeginErrorReadLine();

        try
        {
            return await url.Task.WaitAsync(StartTimeout);
        }
        catch (Exception exception)
        {
            // The compile errors are printed after the line that reports the failure.
            await Task.Delay(TimeSpan.FromSeconds(1));

            lock (output)
                throw new InvalidOperationException($"The Angular dev server did not start. Output:{Environment.NewLine}{output}", exception);
        }
    }
}
