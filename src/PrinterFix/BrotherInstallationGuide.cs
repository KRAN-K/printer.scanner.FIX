using System.Windows;

namespace PrinterFix;

public partial class MainWindow
{
    private void BrotherInstallGuide_Click(object sender, RoutedEventArgs e)
    {
        var connection = MessageBox.Show(
            "Choose the connection you want to set up:\n\nYes = Wi-Fi network\nNo = USB cable\nCancel = Go back",
            "Brother HL-L3210CW installation",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (connection == MessageBoxResult.Cancel) return;

        var wifi = connection == MessageBoxResult.Yes;
        var wifiSteps =
            ? "WI-FI INSTALLATION — BROTHER HL-L3210CW\n\n" +
              "Before you begin\n" +
              "• Turn on the printer and keep it near your Wi-Fi router during setup.\n" +
              "• Connect this PC to the Wi-Fi network you want the printer to use. Avoid guest Wi-Fi.\n" +
              "• Have the network name and password ready.\n\n" +
              "Install\n" +
              "1. Open Brother's official downloads page and select your Windows version.\n" +
              "2. Download the Full Driver & Software Package when it is offered for your OS.\n" +
              "3. Run the downloaded Brother installer yourself and follow its prompts.\n" +
              "4. Choose Wireless Network Connection when asked for the connection type.\n" +
              "5. Follow the installer's instructions to connect the printer to your Wi-Fi network. Do not unplug a cable or power off the printer while setup is running.\n" +
              "6. Finish the installer, then return to PrinterFix and choose Refresh devices.\n\n" +
              "Verify\n" +
              "• Select the Brother queue and choose Diagnose selected printer. Check the driver and port details.\n" +
              "• Open Windows printer settings and print a test page only when you are ready.\n" +
              "• If Windows does not find the printer, confirm the PC and printer are on the same network and check the printer's network report for its IP address. You can then use Test Brother printer IP.";
        var usbSteps = "USB INSTALLATION — BROTHER HL-L3210CW\n\n" +
                  "Before you begin\n" +
                  "• Turn on the printer and have a USB printer cable ready.\n" +
                  "• Keep the USB cable disconnected from the PC until the Brother installer asks you to connect it, unless the installer specifically says otherwise.\n\n" +
                  "Install\n" +
                  "1. Open Brother's official downloads page and select your Windows version.\n" +
                  "2. Download the Full Driver & Software Package when it is offered for your OS.\n" +
                  "3. Run the downloaded Brother installer yourself and follow its prompts.\n" +
                  "4. Choose Local Connection (USB) when asked.\n" +
                  "5. Connect the USB cable to the PC and printer only when prompted by the installer.\n" +
                  "6. Complete setup, then return to PrinterFix and choose Refresh devices.\n\n" +
                  "Verify\n" +
                  "• Select the Brother queue and choose Diagnose selected printer. Check the driver and port details.\n" +
                  "• Open Windows printer settings and print a test page only when you are ready.\n" +
                  "• If Windows does not detect it, try another direct USB port and check Device Manager for an error.";
        var steps = wifi ? wifiSteps : usbSteps;

        MessageBox.Show(
            steps + "\n\nPrinterFix does not download, run, or install drivers for you. Use only Brother's official package. The HL-L3210CW is a printer-only model and has no scanner.",
            "Brother installation guide",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        var openDownloads = MessageBox.Show(
            "Would you like to open Brother's official HL-L3210CW downloads page now?",
            "Open official Brother downloads",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (openDownloads == MessageBoxResult.Yes)
        {
            try
            {
                OpenUrl("https://support.brother.com/g/b/downloadlist.aspx?c=us&lang=en&os=135&prod=hll3210cw_us_eu_as");
                StatusText.Text = $"Opened Brother's official downloads page for { (wifi ? "Wi-Fi" : "USB") } setup. Follow the guide, then refresh devices.";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Could not open Brother's downloads page: {ex.Message}";
            }
        }
        else
        {
            StatusText.Text = $"Brother { (wifi ? "Wi-Fi" : "USB") } installation steps displayed. No drivers were downloaded or installed.";
        }
    }
}
