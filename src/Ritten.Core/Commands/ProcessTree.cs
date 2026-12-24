using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Ritten.Commands;

/// <summary>
/// A process and everything it had started when this was read, to be stopped together. A parent is not trusted to stop
/// what it started: <c>dotnet</c> running a local tool ends as soon as it is told to, and leaves the tool running.
/// </summary>
internal sealed class ProcessTree : IDisposable
{
    // Parents before what they started, so that one hears it is being stopped before it hears its child was.
    private readonly List<Process> _processes;
    private readonly Process _root;

    private ProcessTree(Process root, List<Process> processes)
    {
        _root = root;
        _processes = processes;
    }

    /// <summary>
    /// Reads what <paramref name="root"/> has started, and what that has. The root stays the caller's to dispose.
    /// </summary>
    public static ProcessTree Read(Process root)
    {
        var children = ReadParents().ToLookup(process => process.Parent, process => process.Id);
        var processes = new List<Process> { root };
        var seen = new HashSet<int> { root.Id };
        for (var next = 0; next < processes.Count; next++)
        {
            foreach (var id in children[processes[next].Id].Where(seen.Add))
            {
                try
                {
                    processes.Add(Process.GetProcessById(id));
                }
                catch (ArgumentException)
                {
                    // Ended since it was read.
                }
            }
        }

        return new ProcessTree(root, processes);
    }

    /// <summary>
    /// Tells every process to stop, with <c>SIGTERM</c>. Not for Windows, which has no such signal.
    /// </summary>
    public void Terminate() => Each(process => process.Signal(PosixSignal.SIGTERM));

    /// <summary>
    /// Kills every process still running, with whatever it has started since.
    /// </summary>
    public void Kill() => Each(process => process.Kill(entireProcessTree: true));

    /// <summary>
    /// Completes once every process has ended.
    /// </summary>
    public Task WaitForExit(CancellationToken cancellationToken) =>
        Task.WhenAll(_processes.Select(process => process.WaitForExitAsync(cancellationToken)));

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var process in _processes.Where(process => process != _root))
        {
            process.Dispose();
        }
    }

    private void Each(Action<Process> act)
    {
        foreach (var process in _processes)
        {
            try
            {
                if (!process.HasExited)
                {
                    act(process);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException)
            {
                // Mostly that it ended first; one that cannot be stopped must not keep the others from it.
            }
        }
    }

    // .NET keeps a process's parent to itself, so it is asked of the system. Anywhere it cannot be, a process is
    // taken to have started nothing.
    private static List<(int Id, int Parent)> ReadParents() =>
        OperatingSystem.IsLinux() ? ReadProc() : OperatingSystem.IsMacOS() ? ReadPs() : [];

    private static List<(int Id, int Parent)> ReadProc()
    {
        var processes = new List<(int, int)>();
        foreach (var directory in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(directory), CultureInfo.InvariantCulture, out var id))
            {
                continue;
            }

            try
            {
                // "1234 (name) S 1 …": the name can hold spaces and parentheses, so it is read from the last of them.
                var stat = File.ReadAllText(Path.Combine(directory, "stat"));
                var fields = stat[(stat.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);

                // A zombie has ended, and waits only for its parent to say it knows.
                if (fields[0] != "Z")
                {
                    processes.Add((id, int.Parse(fields[1], CultureInfo.InvariantCulture)));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Ended while it was read, or is not this user's to read, so not one the command started.
            }
        }

        return processes;
    }

    private static List<(int Id, int Parent)> ReadPs()
    {
        var start = new ProcessStartInfo("/bin/ps", ["-axo", "pid=,ppid="]) { RedirectStandardOutput = true, UseShellExecute = false };
        using var ps = Process.Start(start);
        return ps is null
            ? []
            : [.. ps.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Select(ids => (int.Parse(ids[0], CultureInfo.InvariantCulture), int.Parse(ids[1], CultureInfo.InvariantCulture)))];
    }
}
