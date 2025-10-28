namespace Launcher.Search.Everything;

using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

internal static class EverythingNative
{
    private const string DllImportName = "EverythingNative";
    private static readonly object ResolverLock = new();
    private static bool _resolverRegistered;

    internal enum Sort : uint
    {
        NameAscending = 1,
        PathAscending = 3,
        DateModifiedDescending = 14,
    }

    [Flags]
    internal enum RequestFlags : uint
    {
        None = 0,
        FileName = 0x00000001,
        Path = 0x00000002,
        FullPathAndFileName = 0x00000004,
        DateModified = 0x00000040,
        Size = 0x00000010,
    }

    internal enum ErrorCode : uint
    {
        Ok = 0,
        ErrorMemory = 1,
        ErrorIpc = 2,
        ErrorRegisterClassEx = 3,
        ErrorCreateWindow = 4,
        ErrorCreateThread = 5,
        ErrorInvalidIndex = 6,
        ErrorInvalidCall = 7,
        ErrorInvalidRequest = 8,
        ErrorInvalidParameter = 9,
    }

    static EverythingNative()
    {
        RegisterResolver();
    }

    internal static void EnsureLoaded()
    {
        // 访问静态字段以触发类型构造。
        if (!_resolverRegistered)
        {
            RegisterResolver();
        }
    }

    internal static bool IsDatabaseLoaded() => Everything_IsDBLoaded();

    internal static void Reset() => Everything_Reset();

    internal static void ConfigureSearch(string query, uint max, RequestFlags flags, Sort sort)
    {
        Everything_Reset();
        Everything_SetMatchPath(false);
        Everything_SetMatchCase(false);
        Everything_SetMatchWholeWord(false);
        Everything_SetRegex(false);
        Everything_SetMax(max);
        Everything_SetOffset(0);
        Everything_SetRequestFlags((uint)flags);
        Everything_SetSort((uint)sort);
        Everything_SetSearchW(query);
    }

    internal static bool Query(bool wait) => Everything_QueryW(wait);

    internal static uint GetNumResults() => Everything_GetNumResults();

    internal static bool TryGetResultFullPath(uint index, out string result)
    {
        var buffer = new char[260];
        var length = Everything_GetResultFullPathNameW(index, buffer, (uint)buffer.Length);
        if (length == 0)
        {
            result = string.Empty;
            return false;
        }

        if (length >= buffer.Length)
        {
            buffer = new char[length + 1];
            length = Everything_GetResultFullPathNameW(index, buffer, (uint)buffer.Length);
            if (length == 0)
            {
                result = string.Empty;
                return false;
            }
        }

        var actualLength = (int)Math.Min(length, buffer.Length);
        result = new string(buffer, 0, actualLength);
        return !string.IsNullOrEmpty(result);
    }

    internal static string GetResultFileName(uint index)
    {
        var ptr = Everything_GetResultFileNameW(index);
        return ptr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUni(ptr) ?? string.Empty;
    }

    internal static ErrorCode GetLastError() => (ErrorCode)Everything_GetLastError();

    private static void RegisterResolver()
    {
        lock (ResolverLock)
        {
            if (_resolverRegistered)
            {
                return;
            }

            NativeLibrary.SetDllImportResolver(typeof(EverythingNative).Assembly, ResolveLibrary);
            _resolverRegistered = true;
        }
    }

    private static IntPtr ResolveLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!string.Equals(libraryName, DllImportName, StringComparison.Ordinal))
        {
            return IntPtr.Zero;
        }

        var fileName = Environment.Is64BitProcess ? "Everything64.dll" : "Everything32.dll";
        var baseDirectory = AppContext.BaseDirectory ?? string.Empty;
        var candidatePaths = new[]
        {
            Path.Combine(baseDirectory, fileName),
            Path.Combine(baseDirectory, "Native", fileName),
        };

        foreach (var path in candidatePaths)
        {
            if (File.Exists(path))
            {
                return NativeLibrary.Load(path);
            }
        }

        throw new DllNotFoundException($"未找到 {fileName}，请确认 Everything SDK 已复制到输出目录或 Native 目录。");
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetSearchW", CharSet = CharSet.Unicode)]
    private static extern void Everything_SetSearchW(string lpString);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetMatchPath")]
    private static extern void Everything_SetMatchPath(bool enable);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetMatchCase")]
    private static extern void Everything_SetMatchCase(bool enable);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetMatchWholeWord")]
    private static extern void Everything_SetMatchWholeWord(bool enable);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetRegex")]
    private static extern void Everything_SetRegex(bool enable);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetMax")]
    private static extern void Everything_SetMax(uint max);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetOffset")]
    private static extern void Everything_SetOffset(uint offset);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetRequestFlags")]
    private static extern void Everything_SetRequestFlags(uint flags);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_SetSort")]
    private static extern void Everything_SetSort(uint sort);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_QueryW")]
    private static extern bool Everything_QueryW(bool wait);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_GetNumResults")]
    private static extern uint Everything_GetNumResults();

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_GetResultFileNameW")]
    private static extern IntPtr Everything_GetResultFileNameW(uint index);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_GetResultFullPathNameW", CharSet = CharSet.Unicode)]
    private static extern uint Everything_GetResultFullPathNameW(uint index, char[] buffer, uint bufferSize);

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_GetLastError")]
    private static extern uint Everything_GetLastError();

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_Reset")]
    private static extern void Everything_Reset();

    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [DllImport(DllImportName, EntryPoint = "Everything_IsDBLoaded")]
    private static extern bool Everything_IsDBLoaded();
}
