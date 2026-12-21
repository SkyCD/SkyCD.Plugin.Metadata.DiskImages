using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Scanning.Indexing;
using SkyCD.Plugin.Metadata.DiskImages.Vhd.Exceptions;
using SkyCD.Plugin.Metadata.DiskImages.Vhd.Models;
using SkyCD.Plugin.Metadata.DiskImages.Exceptions;
using SkyCD.Plugin.Metadata.DiskImages.Models;

using Microsoft.Extensions.Logging;

using FsDirectory = SkyCD.IO.FileSystem.Directory;
using TemporaryDirectory = SkyCD.IO.FileSystem.TemporaryDirectory;

namespace SkyCD.Plugin.Metadata.DiskImages.Vhd.Import;

/// <summary>
/// Materializes contained files for host indexing one at a time. Each open factory extracts only the
/// requested file into the provider-owned temporary directory, and the returned stream deletes its
/// file as soon as the host disposes it.
/// </summary>
internal static class VhdIndexWorkItems
{
    private const int CopyBufferBytes = 81_920;

    public static async Task<IndexWorkItemSet> CreateAsync(
        IndexWorkItemRequest request,
        DiskImageIndexLimits limits,
        string? temporaryParentDirectory,
        CancellationToken cancellationToken, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        limits.Validate();

        var workspace = FsDirectory.CreateTempDirectory("skycd-vhd-index-", temporaryParentDirectory);

        VhdImage? image = null;
        var gate = new SemaphoreSlim(1, 1);

        try
        {
            image = await OpenImageAsync(request, cancellationToken).ConfigureAwait(false);
            if (!image.HasFileSystems)
            {
                Cleanup(image, workspace);
                return IndexWorkItemSet.Empty;
            }

            var openedImage = image;
            var items = new List<IndexWorkItem>();
            var budget = new ExtractionBudget();
            foreach (var entry in openedImage.EnumerateEntries(limits, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (entry.IsDirectory || !budget.TryReserve(entry.SizeBytes, limits))
                {
                    continue;
                }

                var captured = entry;
                items.Add(new IndexWorkItem(captured.FullPath, captured.SizeBytes,
                    token => ExtractAsync(openedImage, captured, workspace, gate, limits.MaxEntryBytes, token),
                    captured.ModifiedUtc));
            }

            image = null;
            return new IndexWorkItemSet(items, () =>
            {
                Cleanup(openedImage, workspace);
                return ValueTask.CompletedTask;
            });
        }
        catch (OperationCanceledException)
        {
            Cleanup(image, workspace);
            throw;
        }
        catch (Exception exception) when (IsImageFailure(exception))
        {
            Cleanup(image, workspace);
            if (logger?.IsEnabled(LogLevel.Debug) == true)
            {
                logger.LogDebug("Vhd disk image indexing failed ({ExceptionType}).", exception.GetType().Name);
            }

            return IndexWorkItemSet.Empty;
        }
        catch (Exception)
        {
            Cleanup(image, workspace);
            throw;
        }
    }

    private static async Task<VhdImage> OpenImageAsync(IndexWorkItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.SourcePath) && File.Exists(request.SourcePath)
            && IsImageName(request.SourcePath))
        {
            return VhdImage.OpenFromPath(request.SourcePath);
        }

        var stream = await request.OpenSource(cancellationToken).ConfigureAwait(false);
        try
        {
            return VhdImage.Open(stream, request.SourcePath);
        }
        catch
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task<Stream> ExtractAsync(
        VhdImage image,
        VhdFileEntry entry,
        TemporaryDirectory workspace,
        SemaphoreSlim gate,
        long maxEntryBytes,
        CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        FileStream? output = null;

        try
        {
            var path = workspace.GetFilePath($"entry-{Guid.NewGuid():N}.tmp");
            output = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                CopyBufferBytes,
                FileOptions.Asynchronous | FileOptions.SequentialScan | FileOptions.DeleteOnClose);
            using var input = image.OpenEntry(entry);
            await CopyBoundedAsync(input, output, maxEntryBytes, cancellationToken).ConfigureAwait(false);
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            output.Position = 0;

            var stream = output;
            output = null;
            return stream;
        }
        catch
        {
            if (output is not null)
            {
                await output.DisposeAsync().ConfigureAwait(false);
            }

            throw;
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task CopyBoundedAsync(
        Stream input,
        Stream output,
        long maxBytes,
        CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(CopyBufferBytes);
        try
        {
            long written = 0;
            int read;
            while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)
                       .ConfigureAwait(false)) > 0)
            {
                written += read;
                if (written > maxBytes)
                {
                    throw new DiskImageEntryLimitExceededException();
                }

                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static bool IsImageName(string name) =>
        string.Equals(Path.GetExtension(name), ".vhd", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Path.GetExtension(name), ".vhdx", StringComparison.OrdinalIgnoreCase);

    private static bool IsImageFailure(Exception exception) =>
        exception is IOException or InvalidDataException or NotSupportedException or ArgumentException
            or UnauthorizedAccessException or NotImplementedException or InvalidOperationException
            or FormatException or OverflowException;

    private static void Cleanup(VhdImage? image, TemporaryDirectory workspace)
    {
        try
        {
            image?.Dispose();
        }
        finally
        {
            workspace.Dispose();
        }
    }

    private sealed class ExtractionBudget
    {
        private long totalBytes;

        public bool TryReserve(long bytes, DiskImageIndexLimits limits)
        {
            if (bytes < 0 || bytes > limits.MaxEntryBytes || totalBytes + bytes > limits.MaxTotalBytes)
            {
                return false;
            }

            totalBytes += bytes;
            return true;
        }
    }
}
