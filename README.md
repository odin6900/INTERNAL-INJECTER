# INTERNAL_INJECTER

Small Windows GUI tool that demonstrates DLL injection into another process by extracting embedded DLL resources and using Win32 APIs (`OpenProcess`, `VirtualAllocEx`, `WriteProcessMemory`, `CreateRemoteThread`) to call `LoadLibraryA` remotely.

This project targets .NET Framework 4.7.2 and uses C# 7.3.

Important: this is a low-level process injection example intended for research and educational use only. Running or distributing injected code may be illegal or malicious — use responsibly and only on systems and processes you own or are explicitly authorized to test.

Developer

- !ODIN SENPAI!!

Getting started

- Prerequisites
  - Visual Studio (2017 or newer) with .NET Framework 4.7.2 developer pack installed.
  - Build the project for `x64` and `Release` configuration (the injector uses 64-bit process APIs and assumes target process is 64-bit).
  - Run Visual Studio (or the built executable) with Administrator privileges when injecting into other processes.

- Build
  1. Open the solution in Visual Studio.
  2. Select `x64` platform and `Release` configuration.
  3. Build the solution.

Project setup for embedded DLLs

The injector expects three DLL files to be embedded as resources in the project:
- `Client.dll` (extracted separately to `C:\Windows\Temp\Client.dll` in the code)
- `cimgui.dll`
- `AotBst.dll`

To add these DLLs to the project:
1. Add the DLL files to the project (for example into the project root or a `Resources` folder).
2. Select each DLL in Solution Explorer and open Properties.
3. Set `Build Action` to `Embedded Resource`.
4. Set `Copy to Output Directory` to `Do not copy`.

Resource names in code

The code uses fully-qualified embedded resource names such as:
- `INTERNAL_INJECTER.Properties.cimgui.dll`
- `INTERNAL_INJECTER.Properties.AotBst.dll`
- `INTERNAL_INJECTER.Properties.Client.dll`

If your project's default namespace is not `INTERNAL_INJECTER`, either change the default namespace to `INTERNAL_INJECTER` or update the resource names passed to `LODE(...)` and `InjectDllAsync(...)` inside `INJECTER.cs` to match the actual resource paths. The resource name can be confirmed by using `Assembly.GetManifestResourceNames()` while debugging.

Usage

- Launch the built `INTERNAL-INJECTER.exe` (from `bin\\Release\\x64`) as Administrator.
- Press the `Inject` button in the UI to begin extraction and injection sequences.
- The UI will display progress and status messages.

Customizing

- Change the target process by editing the `processName` variable in `INJECTER.cs`.
- The injection workflow is implemented in `InjectDllAsync` and the UI logic in the `btnInject_Click` handler.

Limitations and notes

- This code performs simple LoadLibrary-based injection. It does not perform robust error handling for every edge case and does not attempt to clean up allocated memory or close handles.
- Antivirus or endpoint protection may flag this behavior as suspicious; expect false positives when testing.
- Always test in isolated, legal, and ethical environments (virtual machines recommended).

License

- No license is included. Reuse and modification are permitted only in accordance with applicable laws and with permission where required.

