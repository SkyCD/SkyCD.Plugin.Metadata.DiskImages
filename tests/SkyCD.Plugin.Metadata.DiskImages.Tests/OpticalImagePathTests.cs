using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DiscUtils.Iso9660;
using SkyCD.SDK.Scanning.Indexing;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Metadata.DiskImages.Tests;

public sealed class OpticalImagePathTests : System.IDisposable
{
    private readonly SkyCD.TestSupport.TestWorkspace temporaryWorkspace = new();

    [Theory]
    [InlineData(false, true, "nested/Example.cs")]
    [InlineData(true, true, "nested/Example.cs")]
    [InlineData(false, false, "NESTED/EXAMPLE.CS")]
    [InlineData(true, false, "NESTED/EXAMPLE.CS")]
    public async Task OpticalWorkItemsUseTheActiveFileSystemName(bool useCue, bool useJoliet, string expectedPath)
    {
        using var workspace = new TestWorkspace();
        using var image = new MemoryStream();
        var builder = new CDBuilder { UseJoliet = useJoliet, VolumeIdentifier = "SKYQA" };
        const string expectedContent = "class Example {}";
        builder.AddFile(@"nested\Example.cs", Encoding.UTF8.GetBytes(expectedContent));
        builder.Build(image);
        var path = Path.Combine(workspace.Root, "catalog.iso");
        if (useCue)
        {
            path = BinCueTestImage.WriteSet(workspace.Root, "catalog", image.ToArray(),
                BinCueTestImage.BuildSheet([("MODE1/2048", 0)]));
        }
        else
        {
            await File.WriteAllBytesAsync(path, image.ToArray());
        }

        await using var entries = await new DiskImagesIndexPlugin(temporaryWorkspace.Root).GetWorkItemsAsync(new IndexWorkItemRequest
        {
            FileName = Path.GetFileName(path),
            SizeBytes = new FileInfo(path).Length,
            SourcePath = path,
            OpenSource = _ => Task.FromResult<Stream>(File.OpenRead(path))
        });

        var item = Assert.Single(entries.Items);
        Assert.Equal(expectedPath, item.Name);
        await using var source = await item.OpenSource(CancellationToken.None);
        using var reader = new StreamReader(source);
        Assert.Equal(expectedContent, await reader.ReadToEndAsync());
    }
    public void Dispose() => temporaryWorkspace.Dispose();
}
