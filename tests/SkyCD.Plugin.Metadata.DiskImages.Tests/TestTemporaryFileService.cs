using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Services;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.DiskImages.Tests;

internal sealed class TestTemporaryFileService : IPluginTemporaryFileService
{
    private readonly ConcurrentBag<string> directories = new();

    public string[] ExistingDirectories => directories.Where(Directory.Exists).ToArray();

    public IPluginTemporaryDirectoryLease CreateDirectory(string? parentDirectory = null) =>
        CreateWorkspace();

    public IPluginTemporaryFileLease Create(string fileName) => new FileLease(CreateWorkspace(), fileName);

    public async Task<IPluginTemporaryFileLease> CopyFromAsync(
        Stream source, string fileName, CancellationToken cancellationToken = default)
    {
        var lease = Create(fileName);
        try
        {
            await using var target = File.Create(lease.Path);
            await source.CopyToAsync(target, cancellationToken);
            return lease;
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    private DirectoryLease CreateWorkspace()
    {
        var workspace = new TestWorkspace();
        directories.Add(workspace.Root);
        return new DirectoryLease(workspace);
    }

    private sealed class DirectoryLease(TestWorkspace workspace) : IPluginTemporaryDirectoryLease
    {
        public string Path => workspace.Root;

        public string GetFilePath(string relativePath) => workspace.GetPath(relativePath);

        public Stream CreateFile(string relativePath) => File.Create(GetFilePath(relativePath));

        public string CreateSubdirectory(string relativePath) =>
            Directory.CreateDirectory(GetFilePath(relativePath)).FullName;

        public void Dispose() => workspace.Dispose();
    }

    private sealed class FileLease(DirectoryLease workspace, string fileName) : IPluginTemporaryFileLease
    {
        public string Path { get; } = workspace.GetFilePath(fileName);

        public void Dispose() => workspace.Dispose();
    }
}
