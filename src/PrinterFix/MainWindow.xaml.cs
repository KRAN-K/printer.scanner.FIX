using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Printing;
using System.ServiceProcess;
using System.Windows;

namespace PrinterFix;

public partial class MainWindow : Window
{
    private const string GitHubReleasesUrl = "https://api.github.com/repos/KRAN-K/printer.scanner.FIX/releases?per_page=10";
    private const string BrotherSupportUrl = "https://support.brother.com/g/b/downloadlist.aspx?c=us&lang=en&os=135&prod=hll3210cw_us_eu_as";
    private const string BrotherAndroidGuideUrl = "https://support.brother.com/g/b/faqend.aspx?c=us&faqid=faq00100427_007&lang=en&pfs=1&prod=hll3210cw_us_eu_as";
    private const string BrotherAndroidAppUrl = "https://play.google.com/store/apps/details?id=com.brother.mfc.brprint";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshDevices();
    }

    private async void UpdateButton_Click(object sender, RoutedEventArgs e)
    {
        UpdateButton.IsEnabled = false;
        StatusText.Text = "Checking the PrinterFix GitHub repository for an update...";
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PrinterFix-Updater/1.0");
            var json = await client.GetStringAsync(GitHubReleasesUrl);
            using var document = System.Text.Json.JsonDocument.Parse(json);
            var release = document.RootElement.EnumerateArray()
                .OrderByDescending(item => item.TryGetProperty("created_at", out var date) ? date.GetDateTime() : DateTime.MinValue)
                .FirstOrDefault(item => item.TryGetProperty("assets", out var assets) &&
                    assets.EnumerateArray().Any(asset => asset.GetProperty("name").GetString() == "PrinterFix-win-x64.zip"));
            if (release.ValueKind == System.Text.Json.JsonValueKind.Undefined)
            {
                StatusText.Text = "No installable Windows release is published yet. Check back after the repository build finishes.";
                return;
            }

            var tag = release.GetProperty("tag_name").GetString() ?? "build-0";
            var current = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
            var releaseVersionText = tag.StartsWith("build-", StringComparison.OrdinalIgnoreCase)
                ? "0.0." + tag["build-".Length..] : tag.TrimStart('v');
            if (!Version.TryParse(releaseVersionText, out var available)) available = new Version(0, 0, 0);
            if (available <= current)
            {
                StatusText.Text = $"PrinterFix is up to date (version {current}).";
                return;
            }

            var asset = release.GetProperty("assets").EnumerateArray()
                .First(item => item.GetProperty("name").GetString() == "PrinterFix-win-x64.zip");
            var downloadUrl = asset.GetProperty("browser_download_url").GetString()
                ?? throw new InvalidOperationException("The release download URL is missing.");
            var answer = MessageBox.Show(
                $"A newer PrinterFix version is available.\nInstalled: {current}\nAvailable: {available}\n\nDownload and install it now? PrinterFix will close and reopen after the update.",
                "PrinterFix update available", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) { StatusText.Text = "Update postponed."; return; }

            StatusText.Text = "Downloading the update from GitHub...";
            var zipPath = Path.Combine(Path.GetTempPath(), $"PrinterFix-update-{Guid.NewGuid():N}.zip");
            await File.WriteAllBytesAsync(zipPath, await client.GetByteArrayAsync(downloadUrl));
            var targetDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            var exePath = Environment.ProcessPath ?? Path.Combine(targetDir, "PrinterFix.exe");
            var scriptPath = Path.Combine(Path.GetTempPath(), $"PrinterFix-update-{Guid.NewGuid():N}.ps1");
            static string Ps(string value) => "'" + value.Replace("'", "''") + "'";
            var script = "$ErrorActionPreference = 'Stop'\n"
                + $"Wait-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue\n"
                + $"Expand-Archive -LiteralPath {Ps(zipPath)} -DestinationPath {Ps(targetDir)} -Force\n"
                + $"Start-Process -FilePath {Ps(exePath)}\n"
                + $"Remove-Item -LiteralPath {Ps(zipPath)} -Force -ErrorAction SilentlyContinue\n"
                + $"Remove-Item -LiteralPath {Ps(scriptPath)} -Force -ErrorAction SilentlyContinue\n";
            await File.WriteAllTextAsync(scriptPath, script);
            Process.Start(new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"")
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden
            });
            Application.Current.Shutdown();
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            StatusText.Text = "Update cancelled because Windows elevation was declined.";
        }
        catch (Exception ex) { StatusText.Text = $"Update check failed: {ex.Message}"; }
        finally { if (IsLoaded) UpdateButton.IsEnabled = true; }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        WifiPrintersList.ItemsSource = Array.Empty<WifiPrinterItem>();
        RefreshDevices();
        StatusText.Text = "Installed printers and scanners refreshed. Use Search Wi-Fi to look for additional network printers.";
    }

    private async void WifiSearchButton_Click(object sender, RoutedEventArgs e)
    {
        WifiSearchButton.IsEnabled = false;
        WifiPrintersList.ItemsSource = Array.Empty<WifiPrinterItem>();
        StatusText.Text = "Searching connected local networks for printer services... This can take a few seconds.";
        try
        {
            var found = await WifiPrinterDiscovery.DiscoverAsync();
            var items = found.Select(item => new WifiPrinterItem(
                item.Address, item.Evidence, item.OpenPorts,
                item.OpenPorts.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Any(port => port.Trim() is "9100" or "631" or "515"))).ToList();
            WifiPrintersList.ItemsSource = items;
            var confirmed = items.Count(item => item.IsPrinterService);
            StatusText.Text = items.Count == 0
                ? "No printer services were found on the active local network adapters. Check that the PC and printer are on the same network; some printers block discovery probes."
                : $"Found {confirmed} device(s) with common printer services and {items.Count - confirmed} web-only network device(s). Red rows have a common printer service open; verify the model before adding or installing.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Wi-Fi printer search could not complete: {ex.Message}";
        }
        finally
        {
            WifiSearchButton.IsEnabled = true;
        }
    }

    private void RefreshDevices()
    {
        string printerSummary;
        try
        {
            using var server = new LocalPrintServer();
            var devices = server.GetPrintQueues(new[]
                { EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections })
                .Select(q =>
                {
                    try
                    {
                        q.Refresh();
                        var status = q.QueueStatus.ToString();
                        var jobs = q.NumberOfJobs;
                        return new PrinterItem(q.Name,
                            string.IsNullOrWhiteSpace(status) ? "Ready" : status, jobs);
                    }
                    catch (Exception ex) { return new PrinterItem(q.Name, $"Unavailable: {ex.Message}", 0); }
                }).OrderBy(p => p.Name).ToList();

            PrintersList.ItemsSource = devices;
            printerSummary = devices.Count == 0
                ? "No installed printers found."
                : $"Found {devices.Count} printer(s).";
        }
        catch (Exception ex)
        {
            PrintersList.ItemsSource = Array.Empty<PrinterItem>();
            printerSummary = $"Printer inventory unavailable: {ex.Message}";
        }

        RefreshScanners(printerSummary);
    }

    private void RefreshScanners(string printerSummary)
    {
        var providers = new IScannerProvider[]
        {
            new WindowsScannerProvider(),
            new ScanSnapProvider()
        };
        var scanners = new List<ScannerDevice>();
        var errors = new List<string>();

        foreach (var provider in providers)
        {
            try
            {
                scanners.AddRange(provider.Discover());
            }
            catch (Exception ex)
            {
                errors.Add($"{provider.Name}: {ex.Message}");
            }
        }

        var displayedScanners = scanners
            .GroupBy(device => string.IsNullOrWhiteSpace(device.DeviceId) ? device.Name : device.DeviceId,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        ScannersList.ItemsSource = displayedScanners;

        var scannerSummary = displayedScanners.Count == 0
            ? "No likely scanner devices found in Windows Plug and Play inventory."
            : $"Found {displayedScanners.Count} possible scanner/imaging device(s), including separate ScanSnap detection.";
        string scanSnapHomeSummary;
        try
        {
            var installations = ScannerSoftwareDiscovery.FindScanSnapHome();
            scanSnapHomeSummary = installations.Count == 0
                ? " ScanSnap Home: no uninstall registration found (not conclusive)."
                : " ScanSnap Home: " + string.Join(", ", installations.Select(item => $"{item.Name} {item.Version}")) + ".";
        }
        catch (Exception ex)
        {
            scanSnapHomeSummary = $" ScanSnap Home software check unavailable: {ex.Message}";
        }

        var errorSummary = errors.Count == 0 ? string.Empty : $" Scanner discovery warnings: {string.Join(" | ", errors)}";
        StatusText.Text = $"{printerSummary} {scannerSummary}{scanSnapHomeSummary} Discovery is preliminary; scan readiness and ScanSnap Home integration are not yet verified.{errorSummary}";
    }

    private void DiagnosePrinter_Click(object sender, RoutedEventArgs e)
    {
        if (PrintersList.SelectedItem is not PrinterItem selected)
        {
            StatusText.Text = "Select a printer first.";
            return;
        }

        try
        {
            using var server = new LocalPrintServer();
            var queue = server.GetPrintQueue(selected.Name);
            queue.Refresh();
            var flags = queue.QueueStatus;
            var advice = new List<string>();
            var driverReport = new List<string>
            {
                "INSTALLED WINDOWS PRINTER CONFIGURATION (READ-ONLY)"
            };
            try
            {
                var installed = PrinterDriverDiscovery.FindPrinter(selected.Name);
                if (installed is null)
                {
                    driverReport.Add("Windows did not return a matching Win32_Printer record.");
                }
                else
                {
                    driverReport.Add($"Driver: {installed.DriverName}");
                    driverReport.Add($"Port: {installed.PortName}");
                    driverReport.Add($"Network queue: {(installed.IsNetworkPrinter ? "Yes" : "No")}");
                    driverReport.Add($"Shared: {(installed.IsShared ? "Yes" : "No")}");
                    driverReport.Add($"Print processor: {installed.PrintProcessor ?? "Not reported"}");
                    driverReport.Add($"Data type: {installed.DataType ?? "Not reported"}");

                    driverReport.Add("");
                    driverReport.Add("WINDOWS PLUG AND PLAY CORRELATION (READ-ONLY)");
                    if (string.IsNullOrWhiteSpace(installed.PnpDeviceId))
                    {
                        driverReport.Add("This queue does not expose a local PnP device ID. This is common for network/WSD/shared queues and is not itself an error.");
                    }
                    else
                    {
                        driverReport.Add($"PnP device ID: {installed.PnpDeviceId}");
                        try
                        {
                            var pnp = PrinterPnpDiscovery.FindDevice(installed.PnpDeviceId);
                            if (pnp is null)
                            {
                                driverReport.Add("No matching Win32_PnPEntity record was returned. Windows may not expose a local PnP record for this queue.");
                            }
                            else
                            {
                                driverReport.Add($"PnP device: {pnp.DeviceName}");
                                driverReport.Add($"PnP manufacturer: {pnp.Manufacturer}");
                                driverReport.Add($"Device class: {pnp.DeviceClass}");
                                driverReport.Add($"Device Manager problem code: {(pnp.ProblemCode.HasValue ? pnp.ProblemCode.Value.ToString() : "Not reported")}");
                                driverReport.Add("PnP metadata is a separate Windows evidence source; it does not prove print readiness or physical model identity.");
                            }
                        }
                        catch (Exception pnpError)
                        {
                            driverReport.Add($"PnP correlation unavailable: {pnpError.Message}");
                        }
                    }

                    var identity = PrinterIdentityDiscovery.Identify(selected.Name, installed.DriverName);
                    driverReport.Add("");
                    driverReport.Add("PRINTER IDENTIFICATION (HEURISTIC)");
                    driverReport.Add($"Likely manufacturer: {identity.Manufacturer}");
                    driverReport.Add($"Model hint: {identity.ModelHint}");
                    driverReport.Add($"Evidence confidence: {identity.Confidence}");
                    foreach (var note in identity.Evidence)
                        driverReport.Add($"• {note}");
                    driverReport.Add("Identification is based on Windows queue/driver text; it does not verify the physical device or guarantee an exact model.");

                    if (selected.Name.Contains("HL-L3210CW", StringComparison.OrdinalIgnoreCase) ||
                        installed.DriverName.Contains("HL-L3210CW", StringComparison.OrdinalIgnoreCase))
                        driverReport.Add("For this Brother model, compare the installed driver with the current HL-L3210CW package on Brother's official support page before reinstalling anything.");
                }
            }
            catch (Exception ex)
            {
                driverReport.Add($"Could not inspect Windows printer configuration: {ex.Message}");
            }

            if (flags.HasFlag(PrintQueueStatus.PaperOut)) advice.Add("Load paper in the printer.");
            if (flags.HasFlag(PrintQueueStatus.PaperJam)) advice.Add("Clear the paper jam, then retry.");
            if (flags.HasFlag(PrintQueueStatus.PaperProblem)) advice.Add("Check paper size, tray and feed settings.");
            if (flags.HasFlag(PrintQueueStatus.TonerLow)) advice.Add("Toner is low; prepare a replacement cartridge.");
            if (flags.HasFlag(PrintQueueStatus.NoToner)) advice.Add("The printer reports no toner. Check or replace the toner cartridge.");
            if (flags.HasFlag(PrintQueueStatus.DoorOpen)) advice.Add("Close the printer access door or cover.");
            if (flags.HasFlag(PrintQueueStatus.OutputBinFull)) advice.Add("Empty the output tray.");
            if (flags.HasFlag(PrintQueueStatus.Offline)) advice.Add("Printer is offline. Check power, Wi-Fi/USB and Windows printer status.");
            if (flags.HasFlag(PrintQueueStatus.Error)) advice.Add("Windows reports a printer error. Check the device display and connection.");
            if (flags.HasFlag(PrintQueueStatus.Paused)) advice.Add("The queue is paused. Resume it in Windows printer settings.");
            if (flags.HasFlag(PrintQueueStatus.Busy)) advice.Add("Printer is busy. Wait for the current job to finish.");
            if (flags.HasFlag(PrintQueueStatus.None) || advice.Count == 0) advice.Add("Windows reports no common queue fault. Check the printer display and connection if printing still fails.");

            var summary = $"Printer: {selected.Name}\nQueue status: {flags}\nPending jobs: {queue.NumberOfJobs}\n\n"
                + string.Join("\n", driverReport)
                + "\n\nRecommended checks:\n• " + string.Join("\n• ", advice);
            MessageBox.Show(summary, "Printer diagnosis", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = $"Diagnosis complete for '{selected.Name}'.";
        }
        catch (Exception ex) { StatusText.Text = $"Could not diagnose printer: {ex.Message}"; }
    }


    private void DiagnoseWifi_Click(object sender, RoutedEventArgs e)
    {
        var report = new List<string>
        {
            "WI-FI INTERFACE",
            RunDiagnosticCommand("netsh.exe", "wlan show interfaces"),
            "",
            "IP CONFIGURATION",
            RunDiagnosticCommand("ipconfig.exe", "")
        };

        var text = string.Join(Environment.NewLine, report);
        MessageBox.Show(
            text + Environment.NewLine + Environment.NewLine +
            "What to check next:" + Environment.NewLine +
            "• Confirm Wi-Fi is connected (not just enabled)." + Environment.NewLine +
            "• Connect the PC and Brother printer to the same home network." + Environment.NewLine +
            "• Avoid guest Wi-Fi; it may block devices from seeing each other." + Environment.NewLine +
            "• If the printer is offline, check its wireless status and IP address on the printer's network report." + Environment.NewLine +
            "• Restarting the router or changing network settings is not done automatically by PrinterFix.",
            "Wi-Fi connection diagnosis", MessageBoxButton.OK, MessageBoxImage.Information);
        StatusText.Text = "Wi-Fi report generated locally. No network settings were changed.";
    }

    private static string RunDiagnosticCommand(string fileName, string arguments)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo(fileName, arguments)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(8000))
            {
                process.Kill(entireProcessTree: true);
                return "Command timed out.";
            }

            var output = outputTask.GetAwaiter().GetResult();
            var error = errorTask.GetAwaiter().GetResult();
            var combined = string.IsNullOrWhiteSpace(output) ? error : output;
            return string.IsNullOrWhiteSpace(combined) ? "(No output)" : combined.Trim();
        }
        catch (Exception ex)
        {
            return $"Could not run diagnostic: {ex.Message}";
        }
    }

    private void OpenWifiSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings:network-wifi");

    private async void TestBrotherIp_Click(object sender, RoutedEventArgs e)
    {
        var prompt = new Window
        {
            Title = "Test Brother printer IP",
            Width = 430,
            Height = 190,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            ResizeMode = ResizeMode.NoResize,
            Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#252A32")!
        };
        var panel = new System.Windows.Controls.StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = "Enter the IPv4 address shown on the Brother HL-L3210CW network report.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = System.Windows.Media.Brushes.White,
            Margin = new Thickness(0, 0, 0, 10)
        });
        var addressBox = new System.Windows.Controls.TextBox
        {
            Text = "",
            Height = 30,
            Padding = new Thickness(6),
            ToolTip = "Example: 192.168.1.45"
        };
        panel.Children.Add(addressBox);
        var buttons = new System.Windows.Controls.StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0)
        };
        var testButton = new System.Windows.Controls.Button { Content = "Test address", Width = 105, Height = 32, IsDefault = true, Margin = new Thickness(0, 0, 8, 0) };
        var cancelButton = new System.Windows.Controls.Button { Content = "Cancel", Width = 80, Height = 32, IsCancel = true };
        testButton.Click += (_, _) => prompt.DialogResult = true;
        buttons.Children.Add(testButton);
        buttons.Children.Add(cancelButton);
        panel.Children.Add(buttons);
        prompt.Content = panel;

        if (prompt.ShowDialog() != true) return;
        var address = addressBox.Text.Trim();
        StatusText.Text = $"Testing network reachability to {address}...";
        var result = await BrotherNetworkDiagnostics.TestPrinterAddressAsync(address);
        MessageBox.Show(result, "Brother printer network test", MessageBoxButton.OK, MessageBoxImage.Information);
        StatusText.Text = "Brother printer IP test completed. No printer, router, or firewall settings were changed.";
    }

    private void AndroidSetup_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Brother HL-L3210CW — Android printing" + Environment.NewLine + Environment.NewLine +
            "1. Make sure the printer is connected to your home Wi-Fi network." + Environment.NewLine +
            "2. Connect your Android phone to that same network (not guest Wi-Fi)." + Environment.NewLine +
            "3. Install Brother iPrint&Scan from Google Play, or use Android's print service if available." + Environment.NewLine +
            "4. Open the app and add/search for the HL-L3210CW. If it is not found, check that the phone and printer are on the same network and that the router is not isolating wireless devices." + Environment.NewLine +
            "5. The HL-L3210CW is a printer-only model; it cannot scan." + Environment.NewLine + Environment.NewLine +
            "For Wi-Fi Direct or initial wireless setup, follow Brother's model-specific instructions. PrinterFix does not change the phone's Wi-Fi settings.",
            "Android setup help", MessageBoxButton.OK, MessageBoxImage.Information);
        OpenUrl(BrotherAndroidGuideUrl);
        StatusText.Text = "Opened Brother's official Android and wireless setup guide.";
    }

    private void AndroidApp_Click(object sender, RoutedEventArgs e) =>
        OpenUrl(BrotherAndroidAppUrl);

    private void BrotherButton_Click(object sender, RoutedEventArgs e) => OpenUrl(BrotherSupportUrl);

    private void OpenPrinterSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings:printers");

    private void OpenScannerSettings_Click(object sender, RoutedEventArgs e) =>
        StartProcess("explorer.exe", "ms-settings:printers");

    private void CheckSpooler_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var controller = new ServiceController("Spooler");
            controller.Refresh();
            StatusText.Text = $"Print Spooler: {controller.Status}.";
        }
        catch (Exception ex) { StatusText.Text = $"Unable to inspect Print Spooler: {ex.Message}"; }
    }

    private void RestartSpooler_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            "Restarting Print Spooler temporarily interrupts printing for every printer on this PC. Continue?",
            "Confirm spooler restart", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        try
        {
            using var controller = new ServiceController("Spooler");
            controller.Refresh();
            if (controller.Status != ServiceControllerStatus.Stopped)
                controller.Stop();
            controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
            controller.Start();
            controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
            StatusText.Text = "Print Spooler restarted successfully.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not restart Print Spooler. Try running PrinterFix as administrator. Details: {ex.Message}";
        }
    }

    private void ClearQueue_Click(object sender, RoutedEventArgs e)
    {
        if (PrintersList.SelectedItem is not PrinterItem selected)
        {
            StatusText.Text = "Select a printer first.";
            return;
        }

        var answer = MessageBox.Show(
            $"Cancel all pending print jobs for '{selected.Name}'? This cannot be undone.",
            "Confirm queue cleanup", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        try
        {
            using var server = new LocalPrintServer();
            var queue = server.GetPrintQueue(selected.Name);
            queue.Refresh();
            var jobs = queue.GetPrintJobInfoCollection().ToList();
            foreach (var job in jobs) job.Cancel();
            queue.Commit();
            StatusText.Text = $"Sent cancel requests for {jobs.Count} job(s) in '{selected.Name}'.";
            RefreshDevices();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not clear the queue. Try running PrinterFix as administrator. Details: {ex.Message}";
        }
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    private static void StartProcess(string file, string arguments) =>
        Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = true });

    private sealed record PrinterItem(string Name, string Status, int Jobs);
    private sealed record WifiPrinterItem(string Address, string Evidence, string OpenPorts, bool IsPrinterService);
}
