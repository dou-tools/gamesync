using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace GameSync.Shortcuts;

sealed record ShellLinkData(string TargetPath, string Arguments, string WorkingDirectory, string IconPath, int IconIndex, string Description);

static class ShellLink
{
    const int BufferSize = 1024;
    const int StgmRead = 0;

    public static void Save(string path, ShellLinkData data)
    {
        var link = (IShellLinkW)new CShellLink();
        try
        {
            link.SetPath(data.TargetPath);
            link.SetArguments(data.Arguments);
            link.SetWorkingDirectory(data.WorkingDirectory);
            link.SetDescription(data.Description);
            if (!string.IsNullOrEmpty(data.IconPath)) link.SetIconLocation(data.IconPath, data.IconIndex);
            ((IPersistFile)link).Save(path, true);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    public static ShellLinkData Load(string path)
    {
        var link = (IShellLinkW)new CShellLink();
        try
        {
            ((IPersistFile)link).Load(path, StgmRead);
            var target = new StringBuilder(BufferSize);
            var args = new StringBuilder(BufferSize);
            var dir = new StringBuilder(BufferSize);
            var icon = new StringBuilder(BufferSize);
            var description = new StringBuilder(BufferSize);
            link.GetPath(target, target.Capacity, IntPtr.Zero, 0);
            link.GetArguments(args, args.Capacity);
            link.GetWorkingDirectory(dir, dir.Capacity);
            link.GetIconLocation(icon, icon.Capacity, out var iconIndex);
            link.GetDescription(description, description.Capacity);
            return new ShellLinkData(target.ToString(), args.ToString(), dir.ToString(), icon.ToString(), iconIndex, description.ToString());
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    class CShellLink
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }
}
