using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.FileSystem.Temporary;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.DiskImages.Tests;

internal sealed class TestTemporaryFileService : ITemporaryFileService
{
    private readonly ConcurrentBag<string> directories = new();

    public string[] ExistingDirectories => directories.Where(Directory.Exists).ToArray();

    public ITemporaryDirectoryLease CreateDirectory(string? parentDirectory = null) =>
        CreateWorkspace();

    public ITemporaryFileLease Create(string fileName) => new FileLease(CreateWorkspace(), fileName);

    public async Task<ITemporaryFileLease> CopyFromAsync(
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

    private sealed class DirectoryLease(TestWorkspace workspace) : ITemporaryDirectoryLease
    {
        public string Path => workspace.Root;

        public string GetFilePath(string relativePath) => workspace.GetPath(relativePath);

        public Stream CreateFile(string relativePath) => File.Create(GetFilePath(relativePath));

        public string CreateSubdirectory(string relativePath) =>
            Directory.CreateDirectory(GetFilePath(relativePath)).FullName;

        public void Dispose() => workspace.Dispose();
    }

    private sealed class FileLease(DirectoryLease workspace, string fileName) : ITemporaryFileLease
    {
        public string Path { get; } = workspace.GetFilePath(fileName);

        public void Dispose() => workspace.Dispose();
    }
}
