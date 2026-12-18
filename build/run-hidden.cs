#:property PublishAot=false

// Runs a command on a separate Windows desktop that is never shown.
//
//   dotnet run --file build/run-hidden.cs -- dotnet run --file build/gold-images.cs
//   dotnet run --file build/run-hidden.cs -- dotnet run --file build/capture-screenshots.cs -- --review
//   dotnet run --file build/run-hidden.cs -- examples\code-only\E01_3D_BasicScene\bin\Debug\net10.0\E01_3D_BasicScene.exe
//
// WHAT IT IS FOR. A capture run opens a real window per example, and each one takes the keyboard
// focus from whatever is being typed into. A window belongs to the desktop of its process, and only
// the desktop on screen receives input, so a process started on another desktop cannot take focus,
// the mouse or a key press. The command and everything it starts inherit that desktop: the build,
// the examples, the gold scenes. Rendering is not affected; a capture taken here is the same file,
// byte for byte, as one taken on the visible desktop.
//
// WHAT IT DOES NOT DO. Nothing can be seen or clicked, so it is for runs that end on their own:
// captures, gold images, tests. Standard output, standard error and the exit code pass through.
// The command runs in a job that closes with this script, so stopping the script stops every
// process it started and no invisible window is left behind.
//
// Windows only. On another system the command runs as it is.

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

if (args.Length == 0)
{
    Console.Error.WriteLine("usage: dotnet run --file build/run-hidden.cs -- <command> [arguments]");

    return 2;
}

if (!OperatingSystem.IsWindows())
{
    using var plain = Process.Start(new ProcessStartInfo(args[0], args.Skip(1)) { UseShellExecute = false })!;

    plain.WaitForExit();

    return plain.ExitCode;
}

var desktopName = $"stride-toolkit-hidden-{Environment.ProcessId}";
var desktop = Native.CreateDesktopW(desktopName, null, 0, 0, Native.DesktopAllAccess, 0);

if (desktop == 0) throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateDesktop failed");

var job = Native.CreateJobObjectW(0, null);
var limits = new Native.JobLimits { LimitFlags = Native.KillOnJobClose };

if (job == 0 || !Native.SetInformationJobObject(job, Native.ExtendedLimitInformation, ref limits, Marshal.SizeOf<Native.JobLimits>()))
{
    throw new Win32Exception(Marshal.GetLastWin32Error(), "The job object could not be created");
}

var startup = new Native.StartupInfo { Size = Marshal.SizeOf<Native.StartupInfo>(), Desktop = desktopName };
var commandLine = new StringBuilder(string.Join(' ', args.Select(Quote)));

// Suspended until it is in the job, so that no child of the command can start outside it
if (!Native.CreateProcessW(null, commandLine, 0, 0, inheritHandles: true, Native.CreateSuspended, 0, null, ref startup, out var process))
{
    throw new Win32Exception(Marshal.GetLastWin32Error(), $"'{args[0]}' could not be started");
}

Native.AssignProcessToJobObject(job, process.Process);
Native.ResumeThread(process.Thread);
Native.WaitForSingleObject(process.Process, Native.Infinite);
Native.GetExitCodeProcess(process.Process, out var exitCode);

Native.CloseHandle(process.Thread);
Native.CloseHandle(process.Process);
Native.CloseHandle(job);
Native.CloseDesktop(desktop);

return (int)exitCode;

// The quoting CommandLineToArgvW undoes: quotes around an argument with a space or a quote in it,
// a backslash doubled only where it stands before a quote
static string Quote(string argument)
{
    if (argument.Length > 0 && !argument.Any(c => c is ' ' or '\t' or '"')) return argument;

    var quoted = new StringBuilder("\"");
    var backslashes = 0;

    foreach (var c in argument)
    {
        if (c == '\\')
        {
            backslashes++;

            continue;
        }

        quoted.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes).Append(c);
        backslashes = 0;
    }

    return quoted.Append('\\', backslashes * 2).Append('"').ToString();
}

static class Native
{
    public const uint DesktopAllAccess = 0x000F01FF;
    public const uint CreateSuspended = 0x00000004;
    public const uint KillOnJobClose = 0x00002000;
    public const uint Infinite = 0xFFFFFFFF;
    public const int ExtendedLimitInformation = 9;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct StartupInfo
    {
        public int Size;
        public string? Reserved;
        public string? Desktop;
        public string? Title;
        public int X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public short ShowWindow, Reserved2Size;
        public nint Reserved2, StandardInput, StandardOutput, StandardError;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ProcessInformation
    {
        public nint Process, Thread;
        public uint ProcessId, ThreadId;
    }

    // JOBOBJECT_EXTENDED_LIMIT_INFORMATION, of which only the limit flags are set
    [StructLayout(LayoutKind.Sequential)]
    public struct JobLimits
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass, SchedulingClass;
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern nint CreateDesktopW(string name, string? device, nint deviceMode, uint flags, uint access, nint security);

    [DllImport("user32.dll")]
    public static extern bool CloseDesktop(nint desktop);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern nint CreateJobObjectW(nint security, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool SetInformationJobObject(nint job, int informationClass, ref JobLimits information, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool AssignProcessToJobObject(nint job, nint process);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    public static extern bool CreateProcessW(string? application, StringBuilder commandLine, nint processSecurity, nint threadSecurity, bool inheritHandles, uint flags, nint environment, string? directory, ref StartupInfo startup, out ProcessInformation process);

    [DllImport("kernel32.dll")]
    public static extern uint ResumeThread(nint thread);

    [DllImport("kernel32.dll")]
    public static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("kernel32.dll")]
    public static extern bool GetExitCodeProcess(nint handle, out uint exitCode);

    [DllImport("kernel32.dll")]
    public static extern bool CloseHandle(nint handle);
}