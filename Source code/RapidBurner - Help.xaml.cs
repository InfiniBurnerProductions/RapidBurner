using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace InFinityRAPIDBURNER
{
    public partial class Window1 : Window
    {



        public Window1()
        {
            InitializeComponent();
            this.ResizeMode = ResizeMode.CanMinimize; // Or ResizeMode.NoResize
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Select an ISO Image to Extract";
            openFileDialog.Filter = "ISO Files (*.iso)|*.iso|All Files (*.*)|*.*";

            if (openFileDialog.ShowDialog() != true)
            {
                return;
            }

            string isoPath = openFileDialog.FileName;
            int diskIndex = FindFirstUsbDiskIndex();

            if (diskIndex < 0)
            {
                MessageBox.Show("No USB drive was detected.");
                return;
            }

            MessageBoxResult warning = MessageBox.Show(
                "WARNING: ALL DATA ON DISK " + diskIndex + " WILL BE ERASED AND FORMATTED AS FAT32 BEFORE EXTRACTING THE ISO.",
                "Warning",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (warning != MessageBoxResult.Yes)
            {
                return;
            }

            sasd.IsEnabled = false;
            BurnProgressasdBar.Value = 0;
            ProgressPasdercentText.Text = "0%";
            StatusasdText.Text = "Formatting USB to FAT32...";

            try
            {
                string[] fat32Commands = new[]
                {
                    "select disk " + diskIndex,
                    "clean",
                    "create partition primary",
                    "format fs=fat32 quick",
                    "assign",
                    "exit"
                };

                string output = await RunCustomDiskpartCommandsAsync(fat32Commands);
                string usbDriveLetter = GetDriveLetterForDisk(diskIndex);

                if (string.IsNullOrEmpty(usbDriveLetter))
                {
                    StatusasdText.Text = "Drive letter not found.";
                    MessageBox.Show("Formatted, but could not find the USB drive letter.\n\n" + output);
                    return;
                }

                StatusasdText.Text = "Extracting ISO files...";

                var progress = new Progress<double>(percent =>
                {
                    double clamped = percent < 0 ? 0 : (percent > 100 ? 100 : percent);
                    BurnProgressasdBar.Value = clamped;
                    ProgressPasdercentText.Text = Math.Round(clamped) + "%";
                });

                await Task.Run(() => IsoExtractor.ExtractToFolder(isoPath, usbDriveLetter, progress));

                BurnProgressasdBar.Value = 100;
                ProgressPasdercentText.Text = "100%";
                StatusasdText.Text = "Done!";
                MessageBox.Show("Done! ISO extracted to " + usbDriveLetter);
            }
            catch (Exception ex)
            {
                StatusasdText.Text = "Error!";
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                sasd.IsEnabled = true;
            }
        }

        private int FindFirstUsbDiskIndex()
        {
            using (var searcher = new ManagementObjectSearcher("SELECT Index FROM Win32_DiskDrive WHERE InterfaceType='USB'"))
            {
                foreach (ManagementObject drive in searcher.Get())
                {
                    int index;
                    if (int.TryParse(drive["Index"]?.ToString(), out index))
                    {
                        return index;
                    }
                }
            }

            return -1;
        }

        private string GetDriveLetterForDisk(int diskIndex)
        {
            using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive WHERE Index=" + diskIndex))
            {
                foreach (ManagementObject drive in searcher.Get())
                {
                    foreach (ManagementObject partition in drive.GetRelated("Win32_DiskPartition"))
                    {
                        foreach (ManagementObject logical in partition.GetRelated("Win32_LogicalDisk"))
                        {
                            string id = logical["DeviceID"]?.ToString();
                            if (!string.IsNullOrEmpty(id))
                            {
                                return id + "\\";
                            }
                        }
                    }
                }
            }

            return "";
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
    }
}