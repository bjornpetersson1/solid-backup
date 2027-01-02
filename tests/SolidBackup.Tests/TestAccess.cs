using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace SolidBackup.Tests;

/// <summary>Takes away the access to a file or folder in the way of the system the tests run on, and gives it back.</summary>
internal static class TestAccess
{
    [SupportedOSPlatform("windows")]
    private const FileSystemRights Reading = FileSystemRights.ReadData;

    // What a folder and the files in it need for a file to be made, renamed or deleted.
    [SupportedOSPlatform("windows")]
    private const FileSystemRights Writing = FileSystemRights.Write | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles;

    public static void DenyReading(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Deny(path, Reading);
        }
        else
        {
            File.SetUnixFileMode(path, UnixFileMode.None);
        }
    }

    public static void DenyWriting(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            Deny(folder, Writing);
        }
        else
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }
    }

    public static void Restore(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            DirectoryInfo info = new(folder);
            DirectorySecurity security = info.GetAccessControl();
            security.PurgeAccessRules(CurrentUser());
            info.SetAccessControl(security);
        }
        else
        {
            File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void Deny(string path, FileSystemRights rights)
    {
        if (Directory.Exists(path))
        {
            DirectoryInfo folder = new(path);
            DirectorySecurity security = folder.GetAccessControl();
            security.AddAccessRule(new FileSystemAccessRule(
                CurrentUser(), rights, InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Deny));
            folder.SetAccessControl(security);
        }
        else
        {
            FileInfo file = new(path);
            FileSecurity security = file.GetAccessControl();
            security.AddAccessRule(new FileSystemAccessRule(CurrentUser(), rights, AccessControlType.Deny));
            file.SetAccessControl(security);
        }
    }

    [SupportedOSPlatform("windows")]
    private static SecurityIdentifier CurrentUser()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return identity.User ?? throw new InvalidOperationException("The current user has no security identifier.");
    }
}
