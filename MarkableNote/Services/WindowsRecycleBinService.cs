using MarkableNote.Core.Services.Interfaces;
using System.IO;
using System.Runtime.InteropServices;

namespace MarkableNote.Services;

public sealed class WindowsRecycleBinService : IRecycleBinService
{
    private const uint FofSilent = 0x0004;
    private const uint FofNoConfirmation = 0x0010;
    private const uint FofNoErrorUi = 0x0400;
    private const uint FofxRecycleOnDelete = 0x00080000;

    private const uint OperationFlags =
        FofSilent |
        FofNoConfirmation |
        FofNoErrorUi |
        FofxRecycleOnDelete;

    public Task MoveFileToRecycleBinAsync(
        string absoluteFilePath,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(absoluteFilePath);

        if (!Path.IsPathFullyQualified(absoluteFilePath))
        {
            throw new ArgumentException(
                "Recycle Bin operations require an absolute file path.",
                nameof(absoluteFilePath));
        }

        if (!OperatingSystem.IsWindowsVersionAtLeast(6, 2))
        {
            throw new PlatformNotSupportedException(
                "Windows 8 or later is required for safe Recycle Bin deletion.");
        }

        var normalizedPath = Path.GetFullPath(absoluteFilePath);
        ct.ThrowIfCancellationRequested();

        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var thread = new Thread(() =>
        {
            try
            {
                ct.ThrowIfCancellationRequested();
                MoveFileToRecycleBinCore(normalizedPath);
                completion.SetResult();
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                completion.SetCanceled(ct);
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        })
        {
            IsBackground = true,
            Name = "MarkableNote Recycle Bin"
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        return completion.Task;
    }

    private static void MoveFileToRecycleBinCore(string absoluteFilePath)
    {
        if (!File.Exists(absoluteFilePath))
            throw new FileNotFoundException("Note file not found.", absoluteFilePath);

        object? operationObject = null;
        IShellItem? shellItem = null;

        try
        {
            operationObject = new FileOperationComObject();
            var operation = (IFileOperation)operationObject;

            var shellItemId = typeof(IShellItem).GUID;
            Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(
                absoluteFilePath,
                IntPtr.Zero,
                ref shellItemId,
                out shellItem));

            Marshal.ThrowExceptionForHR(operation.SetOperationFlags(OperationFlags));
            Marshal.ThrowExceptionForHR(operation.DeleteItem(shellItem, IntPtr.Zero));

            var performResult = operation.PerformOperations();
            var abortedResult = operation.GetAnyOperationsAborted(out var wasAborted);

            Marshal.ThrowExceptionForHR(performResult);
            Marshal.ThrowExceptionForHR(abortedResult);

            if (wasAborted)
            {
                throw new IOException(
                    "Windows stopped the Recycle Bin operation before it completed.");
            }

            if (File.Exists(absoluteFilePath))
            {
                throw new IOException(
                    "Windows did not move the note to the Recycle Bin.");
            }
        }
        finally
        {
            if (shellItem is not null)
                Marshal.FinalReleaseComObject(shellItem);

            if (operationObject is not null)
                Marshal.FinalReleaseComObject(operationObject);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(
        string path,
        IntPtr bindContext,
        ref Guid interfaceId,
        [MarshalAs(UnmanagedType.Interface)] out IShellItem shellItem);

    [ComImport]
    [Guid("3AD05575-8857-4850-9277-11B85BDB8E09")]
    private sealed class FileOperationComObject
    {
    }

    [ComImport]
    [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
    }

    [ComImport]
    [Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOperation
    {
        [PreserveSig]
        int Advise(IntPtr progressSink, out uint cookie);

        [PreserveSig]
        int Unadvise(uint cookie);

        [PreserveSig]
        int SetOperationFlags(uint operationFlags);

        [PreserveSig]
        int SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string message);

        [PreserveSig]
        int SetProgressDialog(IntPtr progressDialog);

        [PreserveSig]
        int SetProperties(IntPtr propertyChangeArray);

        [PreserveSig]
        int SetOwnerWindow(IntPtr ownerWindow);

        [PreserveSig]
        int ApplyPropertiesToItem(IShellItem item);

        [PreserveSig]
        int ApplyPropertiesToItems(IntPtr items);

        [PreserveSig]
        int RenameItem(
            IShellItem item,
            [MarshalAs(UnmanagedType.LPWStr)] string newName,
            IntPtr progressSink);

        [PreserveSig]
        int RenameItems(
            IntPtr items,
            [MarshalAs(UnmanagedType.LPWStr)] string newName);

        [PreserveSig]
        int MoveItem(
            IShellItem item,
            IShellItem destinationFolder,
            [MarshalAs(UnmanagedType.LPWStr)] string? newName,
            IntPtr progressSink);

        [PreserveSig]
        int MoveItems(IntPtr items, IShellItem destinationFolder);

        [PreserveSig]
        int CopyItem(
            IShellItem item,
            IShellItem destinationFolder,
            [MarshalAs(UnmanagedType.LPWStr)] string? copyName,
            IntPtr progressSink);

        [PreserveSig]
        int CopyItems(IntPtr items, IShellItem destinationFolder);

        [PreserveSig]
        int DeleteItem(IShellItem item, IntPtr progressSink);

        [PreserveSig]
        int DeleteItems(IntPtr items);

        [PreserveSig]
        int NewItem(
            IShellItem destinationFolder,
            uint fileAttributes,
            [MarshalAs(UnmanagedType.LPWStr)] string name,
            [MarshalAs(UnmanagedType.LPWStr)] string? templateName,
            IntPtr progressSink);

        [PreserveSig]
        int PerformOperations();

        [PreserveSig]
        int GetAnyOperationsAborted(
            [MarshalAs(UnmanagedType.Bool)] out bool anyOperationsAborted);
    }
}
