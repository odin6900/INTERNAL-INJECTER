using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace INTERNAL_INJECTER
{
    // Make Use Build in Release Mode amd x64 
    public partial class INJECTER : Form
    {
        private const int PROCESS_CREATE_THREAD = 0x0002;
        private const int PROCESS_QUERY_INFORMATION = 0x0400;
        private const int PROCESS_VM_OPERATION = 0x0008;
        private const int PROCESS_VM_WRITE = 0x0020;
        private const int PROCESS_VM_READ = 0x0010;
        private const uint MEM_COMMIT = 0x1000;
        private const uint PAGE_READWRITE = 0x04;

        private bool isInjecting = false;
        private int totalDlls = 3; // Total DLLs to inject

        public INJECTER()
        {
            InitializeComponent();

            // Wire up the button click event
            btnInject.Click += btnInject_Click;

            // Set initial progress bar state
            injectProgress.Value = 0;
            injectProgress.Visible = false;

            // Set initial status
            UpdateStatus("Ready to inject...", Color.FromArgb(164, 214, 164));
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, IntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out IntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr lpThreadAttributes, IntPtr dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, IntPtr lpThreadId);

        private void LODE(string resourceName, string outputPath)
        {
            Assembly executingAssembly = Assembly.GetExecutingAssembly();
            using (Stream resourceStream = executingAssembly.GetManifestResourceStream(resourceName))
            {
                if (resourceStream == null)
                {
                    throw new ArgumentException($"Resource '{resourceName}' not found.");
                }
                using (FileStream fileStream = new FileStream(outputPath, FileMode.Create))
                {
                    byte[] buffer = new byte[resourceStream.Length];
                    resourceStream.Read(buffer, 0, buffer.Length);
                    fileStream.Write(buffer, 0, buffer.Length);
                }
            }
        }

        private async Task<bool> InjectDllAsync(string processName, string dllResourceName, string tempDllName, int progressStep)
        {
            try
            {
                // Update progress for DLL extraction
                UpdateProgressBar(progressStep);
                UpdateStatus($"Extracting {tempDllName}...", Color.FromArgb(200, 200, 100));

                await Task.Delay(100); // Small delay for UI update

                string tempDllPath = Path.Combine(Path.GetTempPath(), tempDllName);
                LODE(dllResourceName, tempDllPath);

                // Update progress for process check
                UpdateProgressBar(progressStep + 1);
                UpdateStatus($"Finding {processName} process...", Color.FromArgb(200, 200, 100));

                await Task.Delay(100);

                Process[] targetProcesses = Process.GetProcessesByName(processName);
                if (targetProcesses.Length == 0)
                {
                    UpdateStatus($"Error: {processName} not running!", Color.FromArgb(255, 100, 100));
                    return false;
                }

                Process targetProcess = targetProcesses[0];

                UpdateStatus($"Opening {processName} process...", Color.FromArgb(200, 200, 100));
                await Task.Delay(50);

                IntPtr hProcess = OpenProcess(PROCESS_CREATE_THREAD | PROCESS_QUERY_INFORMATION |
                                              PROCESS_VM_OPERATION | PROCESS_VM_WRITE | PROCESS_VM_READ,
                                              false, targetProcess.Id);

                if (hProcess == IntPtr.Zero)
                {
                    UpdateStatus("Error: Failed to open process!", Color.FromArgb(255, 100, 100));
                    return false;
                }

                UpdateStatus($"Allocating memory for {tempDllName}...", Color.FromArgb(200, 200, 100));
                await Task.Delay(50);

                IntPtr loadLibraryAddr = GetProcAddress(GetModuleHandle("kernel32.dll"), "LoadLibraryA");
                if (loadLibraryAddr == IntPtr.Zero)
                {
                    UpdateStatus("Error: Failed to find LoadLibraryA!", Color.FromArgb(255, 100, 100));
                    return false;
                }

                IntPtr allocMemAddress = VirtualAllocEx(hProcess, IntPtr.Zero, (IntPtr)tempDllPath.Length, MEM_COMMIT, PAGE_READWRITE);
                if (allocMemAddress == IntPtr.Zero)
                {
                    UpdateStatus("Error: Failed to allocate memory!", Color.FromArgb(255, 100, 100));
                    return false;
                }

                UpdateStatus($"Writing {tempDllName} to process...", Color.FromArgb(200, 200, 100));
                await Task.Delay(50);

                if (!WriteProcessMemory(hProcess, allocMemAddress, Encoding.ASCII.GetBytes(tempDllPath),
                    (uint)tempDllPath.Length, out IntPtr bytesWritten) || bytesWritten == IntPtr.Zero)
                {
                    UpdateStatus("Error: Failed to write to memory!", Color.FromArgb(255, 100, 100));
                    return false;
                }

                UpdateStatus($"Injecting {tempDllName}...", Color.FromArgb(200, 200, 100));
                await Task.Delay(50);

                if (CreateRemoteThread(hProcess, IntPtr.Zero, IntPtr.Zero, loadLibraryAddr,
                    allocMemAddress, 0, IntPtr.Zero) == IntPtr.Zero)
                {
                    UpdateStatus("Error: Failed to create remote thread!", Color.FromArgb(255, 100, 100));
                    return false;
                }

                // Update progress for successful injection
                UpdateProgressBar(progressStep + 2);
                UpdateStatus($"{tempDllName} injected successfully!", Color.FromArgb(164, 214, 164));

                await Task.Delay(200); // Brief success display

                return true;
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error: {ex.Message}", Color.FromArgb(255, 100, 100));
                return false;
            }
        }

        private void UpdateStatus(string message, Color color)
        {
            if (statusLabel.InvokeRequired)
            {
                statusLabel.Invoke(new Action(() =>
                {
                    statusLabel.Text = message;
                    lblStatusIcon.ForeColor = color;
                }));
            }
            else
            {
                statusLabel.Text = message;
                lblStatusIcon.ForeColor = color;
            }
        }

        private void UpdateProgressBar(int value)
        {
            if (injectProgress.InvokeRequired)
            {
                injectProgress.Invoke(new Action(() =>
                {
                    int progressValue = (value * 100) / (totalDlls * 3); // 3 steps per DLL
                    injectProgress.Value = Math.Min(progressValue, 100);
                }));
            }
            else
            {
                int progressValue = (value * 100) / (totalDlls * 3); // 3 steps per DLL
                injectProgress.Value = Math.Min(progressValue, 100);
            }
        }

        // Add the 3 Dll in your project Solution Explorer Properties add the dll there
        // Make Sure the Dll Build Action is Embedded Resource and Copy to Output Directory is Do not copy
        // For the INTERNAL_INJECTER.Properties Make sure the Default Namespace of your project For the my namespace is INTERNAL_INJECTER
        private async void btnInject_Click(object sender, EventArgs e)
        {
            if (isInjecting) return;

            isInjecting = true;
            btnInject.Enabled = false;

            // Reset and show progress bar
            injectProgress.Visible = true;
            injectProgress.Value = 0;

            UpdateStatus("Starting injection process...", Color.FromArgb(164, 214, 164));

            string processName = "HD-Player";
            bool allSuccessful = true;
            int currentProgress = 0;

            try
            {
                // Step 1: Check if temp directory exists
                if (!Directory.Exists(@"C:\Windows\Temp"))
                {
                    UpdateStatus("Error: Temp directory not accessible!", Color.FromArgb(255, 100, 100));
                    allSuccessful = false;
                    goto Cleanup;
                }

                // Step 2: Extract and inject Client.dll
                UpdateStatus("Preparing Client.dll...", Color.FromArgb(164, 214, 164));

                try
                {
                    LODE("INTERNAL_INJECTER.Properties.Client.dll", @"C:\Windows\Temp\Client.dll");
                    UpdateProgressBar(++currentProgress);
                    UpdateStatus("Client.dll extracted successfully!", Color.FromArgb(164, 214, 164));
                    await Task.Delay(100);
                }
                catch (Exception)
                {
                    UpdateStatus("Error: Failed to extract Client.dll!", Color.FromArgb(255, 100, 100));
                    allSuccessful = false;
                    goto Cleanup;
                }

                // Step 3: Inject cimgui.dll
                UpdateStatus("Injecting cimgui.dll...", Color.FromArgb(164, 214, 164));

                bool cimguiResult = await InjectDllAsync(processName,
                    "INTERNAL_INJECTER.Properties.cimgui.dll",
                    "cimgui.dll",
                    currentProgress);

                currentProgress += 3; // 3 steps for each DLL injection

                if (!cimguiResult)
                {
                    allSuccessful = false;
                    goto Cleanup;
                }

                // Step 4: Inject AotBst.dll
                UpdateStatus("Injecting AotBst.dll...", Color.FromArgb(164, 214, 164));

                bool aotBstResult = await InjectDllAsync(processName,
                    "INTERNAL_INJECTER.Properties.AotBst.dll",
                    "AotBst.dll",
                    currentProgress);

                currentProgress += 3;

                if (!aotBstResult)
                {
                    allSuccessful = false;
                    goto Cleanup;
                }

                // Final step: Complete
                UpdateProgressBar(100);

                if (allSuccessful)
                {
                    UpdateStatus("All DLLs injected successfully!", Color.FromArgb(100, 255, 100));

                    // Flash success color
                    for (int i = 0; i < 3; i++)
                    {
                        lblStatusIcon.ForeColor = Color.FromArgb(100, 255, 100);
                        await Task.Delay(200);
                        lblStatusIcon.ForeColor = Color.FromArgb(164, 214, 164);
                        await Task.Delay(200);
                    }

                    lblStatusIcon.ForeColor = Color.FromArgb(100, 255, 100);

                    // Auto-close after successful injection
                    await Task.Delay(1500);
                    Environment.Exit(0);
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Critical Error: {ex.Message}", Color.FromArgb(255, 100, 100));
                allSuccessful = false;
            }

        Cleanup:
            if (!allSuccessful)
            {
                UpdateStatus("Injection failed! Please try again.", Color.FromArgb(255, 100, 100));

                // Reset button after delay
                await Task.Delay(2000);
                btnInject.Enabled = true;
                isInjecting = false;
                injectProgress.Visible = false;
                UpdateStatus("Ready to inject...", Color.FromArgb(164, 214, 164));
            }
        }
    }
}