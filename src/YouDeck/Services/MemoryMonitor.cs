using System.Diagnostics;
using System.Runtime.InteropServices;

namespace YouDeck.Services;

/// <summary>
/// Measures total working-set RAM used by the YouDeck host and its WebView2 browser/renderer tree.
/// </summary>
public static class MemoryMonitor
{
    private const uint Th32csSnapProcess = 0x00000002;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry32W
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32FirstW(IntPtr hSnapshot, ref ProcessEntry32W lppe);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32NextW(IntPtr hSnapshot, ref ProcessEntry32W lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);

    public static long GetTotalMemoryMegabytes(int browserProcessId)
    {
        var targetPids = new HashSet<int> { Environment.ProcessId };

        if (browserProcessId > 0)
        {
            targetPids.Add(browserProcessId);
            CollectDescendantPids(browserProcessId, targetPids);
        }

        long totalBytes = 0;
        foreach (var pid in targetPids)
        {
            try
            {
                using var proc = Process.GetProcessById(pid);
                totalBytes += proc.WorkingSet64;
            }
            catch
            {
                // Ignore processes that exited between snapshot and query.
            }
        }

        return totalBytes / (1024L * 1024L);
    }

    private static void CollectDescendantPids(int rootPid, HashSet<int> targetPids)
    {
        var snapshot = CreateToolhelp32Snapshot(Th32csSnapProcess, 0);
        if (snapshot == IntPtr.Zero || snapshot == new IntPtr(-1))
        {
            return;
        }

        try
        {
            var childrenByParent = new Dictionary<int, List<int>>();
            var entry = new ProcessEntry32W { dwSize = (uint)Marshal.SizeOf<ProcessEntry32W>() };

            if (Process32FirstW(snapshot, ref entry))
            {
                do
                {
                    var pid = unchecked((int)entry.th32ProcessID);
                    var parentPid = unchecked((int)entry.th32ParentProcessID);
                    if (!childrenByParent.TryGetValue(parentPid, out var list))
                    {
                        list = [];
                        childrenByParent[parentPid] = list;
                    }
                    list.Add(pid);
                }
                while (Process32NextW(snapshot, ref entry));
            }

            var queue = new Queue<int>();
            queue.Enqueue(rootPid);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (!childrenByParent.TryGetValue(current, out var children))
                {
                    continue;
                }

                foreach (var child in children)
                {
                    if (targetPids.Add(child))
                    {
                        queue.Enqueue(child);
                    }
                }
            }
        }
        finally
        {
            _ = CloseHandle(snapshot);
        }
    }
}
