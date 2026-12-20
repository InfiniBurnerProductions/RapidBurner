using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace InFinityRAPIDBURNER
{
    public partial class MainWindow : Window
    {
        private readonly List<string> myList = new List<string>();
        private string selectedIsoPath = "";

        private const uint GENERIC_READ = 0x80000000;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint FILE_SHARE_READ = 0x00000001;
        private const uint FILE_SHARE_WRITE = 0x00000002;
        private const uint OPEN_EXISTING = 3;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80;

        public MainWindow()
        {
            InitializeComponent();
            this.ResizeMode = ResizeMode.CanMinimize; // Or ResizeMode.NoResize
            LoadUsbDrives();
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern SafeFileHandle CreateFile(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        private void LoadUsbDrives()
        {
            myList.Clear();

            using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'"))
            {
                foreach (ManagementObject drive in searcher.Get())
                {
                    string letter = "";
                    foreach (ManagementObject partition in drive.GetRelated("Win32_DiskPartition"))
                    {
                        foreach (ManagementObject logical in partition.GetRelated("Win32_LogicalDisk"))
                        {
                            letter = " (" + logical["DeviceID"] + ")";
                        }
                    }

                    myList.Add("Disk " + drive["Index"] + " - " + drive["Model"] + letter);
                }
            }

            UsbComboBox.ItemsSource = null;
            UsbComboBox.ItemsSource = myList;
        }

        private void BurnIsoToPhysicalDrive(string isoFilePath, int diskIndex, IProgress<double> progress)
        {
            string physicalPath = @"\\.\PhysicalDrive" + diskIndex;
            const int sectorSize = 512;
            byte[] buffer = new byte[1024 * 1024]; // 1 MB (divisible by 512)

            using (SafeFileHandle handle = CreateFile(
                physicalPath,
                GENERIC_READ | GENERIC_WRITE,
                FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero,
                OPEN_EXISTING,
                FILE_ATTRIBUTE_NORMAL,
                IntPtr.Zero))
            {
                if (handle.IsInvalid)
                {
                    int err = Marshal.GetLastWin32Error();
                    throw new IOException("Failed to open " + physicalPath + " (Win32 error " + err + "). Run Visual Studio as Administrator and ensure no other app is using the drive.");
                }

                using (var isoStream = new FileStream(isoFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var usbStream = new FileStream(handle, FileAccess.ReadWrite))
                {
                    long totalBytes = isoStream.Length;
                    long writtenBytes = 0;
                    int bytesRead;

                    while ((bytesRead = isoStream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        int bytesToWrite = bytesRead;

                        // Raw disk writes expect sector-aligned byte counts (512-byte blocks)
                        int remainder = bytesToWrite % sectorSize;
                        if (remainder != 0)
                        {
                            int paddedLength = bytesToWrite + (sectorSize - remainder);
                            Array.Clear(buffer, bytesToWrite, paddedLength - bytesToWrite);
                            bytesToWrite = paddedLength;
                        }

                        usbStream.Write(buffer, 0, bytesToWrite);
                        writtenBytes += bytesRead;

                        if (totalBytes > 0)
                        {
                            double percent = (double)writtenBytes / totalBytes * 100.0;
                            progress?.Report(percent);
                        }
                    }

                    usbStream.Flush();
                }
            }
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            string selectedUsb = UsbComboBox.SelectedItem as string;
            if (string.IsNullOrEmpty(selectedUsb))
            {
                MessageBox.Show("Please select a USB drive first.");
                return;
            }

            if (string.IsNullOrEmpty(selectedIsoPath) || !File.Exists(selectedIsoPath))
            {
                MessageBox.Show("Please select a valid ISO file first.");
                return;
            }

            // Extracts the number from "Disk 1 - Model (E:)" -> "1"
            string diskNumberText = selectedUsb.Split(' ')[1];
            int diskIndex;
            if (!int.TryParse(diskNumberText, out diskIndex))
            {
                MessageBox.Show("Could not read the selected disk index.");
                return;
            }

            MessageBoxResult warning = MessageBox.Show(
                "WARNING: ALL DATA ON DISK " + diskIndex + " WILL BE OVERWRITTEN RAW WITH THE ISO IMAGE.",
                "Warning",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (warning != MessageBoxResult.Yes)
            {
                return;
            }

            StartButton.IsEnabled = false;
            BurnProgressBar.Value = 0;
            ProgressPercentText.Text = "0%";
            StatusText.Text = "Preparing disk...";

            try
            {
                // Cleans partition metadata before raw block writing
                string[] cleanCommands = new[]
                {
                    "select disk " + diskIndex,
                    "clean",
                    "exit"
                };
                await RunCustomDiskpartCommandsAsync(cleanCommands);

                StatusText.Text = "Burning ISO raw to USB...";

                var progress = new Progress<double>(percent =>
                {
                    double clamped = percent < 0 ? 0 : (percent > 100 ? 100 : percent);
                    BurnProgressBar.Value = clamped;
                    ProgressPercentText.Text = Math.Round(clamped) + "%";
                });

                await Task.Run(() => BurnIsoToPhysicalDrive(selectedIsoPath, diskIndex, progress));

                BurnProgressBar.Value = 100;
                ProgressPercentText.Text = "100%";
                StatusText.Text = "Done!";

                LoadUsbDrives();
                MessageBox.Show("Done! Raw ISO written to Disk " + diskIndex + ".");
            }
            catch (Exception ex)
            {
                StatusText.Text = "Error!";
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                StartButton.IsEnabled = true;
            }
        }

        public static async Task<string> RunCustomDiskpartCommandsAsync(string[] commands)
        {
            string tempScriptPath = Path.GetTempFileName();
            File.WriteAllLines(tempScriptPath, commands);

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "diskpart.exe",
                    Arguments = "/s \"" + tempScriptPath + "\"",
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var process = Process.Start(psi))
                {
                    if (process == null) return string.Empty;

                    string output = await Task.Run(() =>
                    {
                        string result = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();
                        return result;
                    });

                    return output;
                }
            }
            finally
            {
                if (File.Exists(tempScriptPath))
                {
                    File.Delete(tempScriptPath);
                }
            }
        }

        private void UsbComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadUsbDrives();
        }

        private void UsbComboBox_SelectionChanged_1(object sender, SelectionChangedEventArgs e)
        {
        }

        private void SelectIsoButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Select an ISO Image";
            openFileDialog.Filter = "ISO Files (*.iso)|*.iso|All Files (*.*)|*.*";

            if (openFileDialog.ShowDialog() == true)
            {
                selectedIsoPath = openFileDialog.FileName;
                IsoPathTextBox.Text = selectedIsoPath;
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Window1 win1 = new Window1();
            win1.Owner = this; // Optional: keeps Window1 tied to MainWindow
            win1.Show();
        }
    }
}