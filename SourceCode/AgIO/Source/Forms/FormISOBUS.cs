using AgIO.Controls;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace AgIO
{
    public partial class FormISOBUS : Form
    {
        // TODO: separate the logic in this Form into another class
        private Process aogTaskControllerProcess;
        private readonly object logLock = new object();
        private readonly Queue<string> pendingLog = new Queue<string>();
        private int pendingLogLength;
        private int omittedLogLines;
        private readonly Timer logTimer;

        // The number of channels to offer per adapter, as the items are named in cboxRadioAdapter
        private static readonly Dictionary<string, int> adapterChannels = new Dictionary<string, int>
        {
            { "PEAK-PCAN", 16 },
            { "InnoMaker-USB2CAN", 2 },
            { "Rusoku-TouCAN", 16 },
            { "SYS-TEC-USB2CAN", 2 },
            { "CandleLight", 4 },
            { "Kvaser", 8 }
        };

        // Adapters that connect over the network: the channel is the device's address
        private static readonly Dictionary<string, string> adapterAddressHints = new Dictionary<string, string>
        {
            { "Proemion", "IP address of the CANlink device, optionally followed by :port" },
            { "CANsub", "Host name or IP address of the CANsub, optionally followed by @channel (1 to 4)" }
        };

        public FormISOBUS()
        {
            InitializeComponent();
            if (components == null) components = new System.ComponentModel.Container();
            logTimer = new Timer(components) { Interval = 200 };
            logTimer.Tick += (_, __) => FlushPendingLog();
            logTimer.Start();
            cboxRadioAdapter.SelectedIndex = Properties.Settings.Default.isobus_canAdapterIndex;
            cboxRadioChannel.SelectedIndex = Properties.Settings.Default.isobus_canChannelIndex;
            textBoxCanAddress.Text = Properties.Settings.Default.isobus_canAddress;
        }

        public bool IsTaskControllerRunning => aogTaskControllerProcess != null && !aogTaskControllerProcess.HasExited;

        private bool IsAddressAdapter()
        {
            return cboxRadioAdapter.SelectedItem != null && adapterAddressHints.ContainsKey(cboxRadioAdapter.SelectedItem.ToString());
        }

        private void btnOpenIsobus_Click(object sender, EventArgs e)
        {
            StartAogTaskController();
        }

        private void btnCloseIsobus_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.isobus_isOn = false;
            StopAogTaskControllerProcess();
        }

        public void StartAogTaskController()
        {
            lock (logLock)
            {
                pendingLog.Clear();
                pendingLogLength = 0;
                omittedLogLines = 0;
            }
            textBoxRcv.Clear();
            try
            {
                string path = GetInstallationPath();
                if (string.IsNullOrEmpty(path))
                {
                    MessageBox.Show("AOG-TaskController is not installed??");
                    return;
                }

                // Check the address before stopping a running AOG-TaskController
                string channel = cboxRadioChannel.SelectedItem?.ToString() ?? "";
                if (IsAddressAdapter())
                {
                    channel = textBoxCanAddress.Text.Trim();
                    if (channel.Length == 0 || channel.Any(char.IsWhiteSpace) || channel.Contains("\""))
                    {
                        MessageBox.Show(adapterAddressHints[cboxRadioAdapter.SelectedItem.ToString()], "Enter the device's address");
                        return;
                    }
                }

                // Stop any other running instances
                Process[] processes = Process.GetProcessesByName("AOG-TaskController");
                foreach (Process process in processes)
                {
                    process.Kill();
                }

                path += @"\bin\AOG-TaskController.exe";

                var arguments = $"--can_adapter={cboxRadioAdapter.SelectedItem} --can_channel={channel} --log_level=debug  --log2file";

                aogTaskControllerProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = path,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    },
                    EnableRaisingEvents = true
                };

                aogTaskControllerProcess.OutputDataReceived += AogTaskControllerProcess_OutputDataReceived;
                aogTaskControllerProcess.ErrorDataReceived += AogTaskControllerProcess_OutputDataReceived;
                aogTaskControllerProcess.Exited += (_, __) =>
                {
                    UpdateComponentVisibility();
                };
                aogTaskControllerProcess.Start();
                aogTaskControllerProcess.BeginOutputReadLine();
                aogTaskControllerProcess.BeginErrorReadLine();

                UpdateComponentVisibility();

                Properties.Settings.Default.isobus_isOn = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        public void StopAogTaskControllerProcess()
        {
            try
            {
                if (aogTaskControllerProcess == null || aogTaskControllerProcess.HasExited)
                    return;

                aogTaskControllerProcess.CloseMainWindow();
                var startTime = DateTime.UtcNow;
                while (!aogTaskControllerProcess.HasExited)
                {
                    if ((DateTime.UtcNow - startTime).TotalSeconds > 5)
                    {
                        aogTaskControllerProcess.Kill(); // Force close if not exiting gracefully
                        break;
                    }
                    Application.DoEvents();
                }
                aogTaskControllerProcess.Close();
                aogTaskControllerProcess = null;
                AppendLog(">>> AOG-TaskController.exe stopped");
                UpdateComponentVisibility();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateComponentVisibility();
        }

        private void AogTaskControllerProcess_OutputDataReceived(object sender, DataReceivedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                AppendLog(e.Data);
            }
        }

        private const int MaxLogLength = 100000; // Limit to 100,000 characters
        private void AppendLog(string message)
        {
            if (IsDisposed || Disposing || string.IsNullOrEmpty(message)) return;
            if (message.Length > 8192) message = message.Substring(0, 8192) + " [truncated]";
            string line = message + Environment.NewLine;
            // stdout/stderr readers must never wait for the WinForms message loop.
            lock (logLock)
            {
                pendingLog.Enqueue(line);
                pendingLogLength += line.Length;
                while (pendingLogLength > MaxLogLength)
                {
                    pendingLogLength -= pendingLog.Dequeue().Length;
                    omittedLogLines++;
                }
            }
        }

        private void FlushPendingLog()
        {
            if (IsDisposed || Disposing || !Visible) return;
            var batch = new StringBuilder();
            lock (logLock)
            {
                if (omittedLogLines > 0)
                {
                    batch.AppendLine(">>> Log view skipped " + omittedLogLines + " older lines; see TC log file.");
                    omittedLogLines = 0;
                }
                while (pendingLog.Count > 0 && batch.Length < 16384)
                {
                    string line = pendingLog.Dequeue();
                    pendingLogLength -= line.Length;
                    batch.Append(line);
                }
            }
            if (batch.Length == 0) return;
            // Trim in chunks instead of rewriting the textbox for each CAN message.
            if (textBoxRcv.TextLength + batch.Length > MaxLogLength)
            {
                int remove = Math.Min(textBoxRcv.TextLength,
                    Math.Max(MaxLogLength / 4, textBoxRcv.TextLength + batch.Length - MaxLogLength));
                textBoxRcv.Select(0, remove);
                textBoxRcv.SelectedText = string.Empty;
            }
            textBoxRcv.AppendText(batch.ToString());
        }

        private void btnIsobusOK_Click(object sender, EventArgs e)
        {
            Hide();
        }

        private void linkDownloadIsobus_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://www.github.com/GwnDaan/AOG-TaskController",
                    UseShellExecute = true // Required to open URLs in the browser
                });
            }
            catch (Exception ex)
            {
                // Handle exceptions (e.g., no default browser set)
                MessageBox.Show($"An error occurred: {ex.Message}");
            }
        }

        private static string GetInstallationPath()
        {
            string path = @"SOFTWARE\AOG-TaskController";

            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (RegistryKey key = baseKey.OpenSubKey(path))
                {
                    if (key != null)
                    {
                        return key.GetValue("").ToString();
                    }
                }
            }

            return null;
        }

        private void UpdateComponentVisibility()
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                if (!IsHandleCreated) return;
                try { BeginInvoke(new Action(UpdateComponentVisibility)); }
                catch (InvalidOperationException) { /* The window closed during process exit. */ }
            }
            else
            {
                string path = GetInstallationPath();
                if (string.IsNullOrEmpty(path))
                {
                    flowLayoutDownloadIsobus.Visible = true;
                    flowLayoutCANAdapter.Visible = false;
                    btnOpenIsobus.Visible = false;
                    btnCloseIsobus.Visible = false;
                    cboxRadioAdapter.Enabled = false;
                    textBoxRcv.Visible = false;
                }
                else if (aogTaskControllerProcess == null || aogTaskControllerProcess.HasExited)
                {
                    flowLayoutDownloadIsobus.Visible = false;
                    flowLayoutCANAdapter.Visible = true;
                    btnOpenIsobus.Visible = true;
                    btnCloseIsobus.Visible = false;
                    cboxRadioAdapter.Enabled = true;
                    textBoxRcv.Visible = true;
                }
                else
                {
                    flowLayoutDownloadIsobus.Visible = false;
                    flowLayoutCANAdapter.Visible = true;
                    btnOpenIsobus.Visible = false;
                    btnCloseIsobus.Visible = true;
                    cboxRadioAdapter.Enabled = false;
                    textBoxRcv.Visible = true;
                }
                UpdateChannelSelection();
            }
        }

        private void cboxRadioAdapter_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateChannelSelection();
            Properties.Settings.Default.isobus_canAdapterIndex = cboxRadioAdapter.SelectedIndex;
        }

        private void UpdateChannelSelection()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateChannelSelection));
            }
            else
            {
                string path = GetInstallationPath();
                if (string.IsNullOrEmpty(path))
                {
                    flowLayoutChannel.Visible = false;
                    cboxRadioChannel.Enabled = false;
                }
                else
                {
                    // Check if current adapter allows channel selection
                    string adapter = cboxRadioAdapter.SelectedItem.ToString();

                    if (adapterAddressHints.ContainsKey(adapter))
                    {
                        // A network adapter: the device's address instead of a channel number
                        flowLayoutChannel.Visible = true;
                        flowLayoutChannel.Width = 240;
                        lblChannel.Text = "Address";
                        cboxRadioChannel.Visible = false;
                        textBoxCanAddress.Visible = true;
                        textBoxCanAddress.Enabled = aogTaskControllerProcess == null || aogTaskControllerProcess.HasExited;
                        return;
                    }

                    flowLayoutChannel.Width = 133;
                    lblChannel.Text = "Channel";
                    cboxRadioChannel.Visible = true;
                    textBoxCanAddress.Visible = false;

                    if (adapterChannels.ContainsKey(adapter))
                    {
                        flowLayoutChannel.Visible = true;
                        cboxRadioChannel.Items.Clear();
                        for (int i = 1; i <= adapterChannels[adapter]; i++)
                        {
                            cboxRadioChannel.Items.Add(i);
                        }
                    }
                    else
                    {
                        flowLayoutChannel.Visible = false;
                    }

                    // Set the channel index to the known item, only if the adapter is the same
                    if (Properties.Settings.Default.isobus_canAdapterIndex == cboxRadioAdapter.SelectedIndex)
                    {
                        cboxRadioChannel.SelectedIndex = Properties.Settings.Default.isobus_canChannelIndex;
                    }
                    else
                    {
                        cboxRadioChannel.SelectedIndex = 0;
                    }

                    // Disable channel selection if the process is running
                    if (aogTaskControllerProcess == null || aogTaskControllerProcess.HasExited)
                    {
                        cboxRadioChannel.Enabled = true;
                    }
                    else
                    {
                        cboxRadioChannel.Enabled = false;
                    }
                }
            }
        }

        private void cboxRadioChannel_SelectedIndexChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.isobus_canChannelIndex = cboxRadioChannel.SelectedIndex;
        }

        private void textBoxCanAddress_TextChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.isobus_canAddress = textBoxCanAddress.Text.Trim();
        }

        private void textBoxCanAddress_Click(object sender, EventArgs e)
        {
            FormLoop loop = Owner as FormLoop ?? Application.OpenForms.OfType<FormLoop>().FirstOrDefault();
            if (loop != null && loop.isKeyboardOn)
            {
                textBoxCanAddress.ShowKeyboard(this);
            }
        }
    }
}
