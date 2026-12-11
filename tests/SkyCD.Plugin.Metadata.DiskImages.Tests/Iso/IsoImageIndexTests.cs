using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Indexing;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.DiskImages;
using Xunit;
using SkyCD.Plugin.Metadata.DiskImages.Iso.Models;
using SkyCD.Plugin.Metadata.DiskImages.Models;

namespace SkyCD.Plugin.Metadata.DiskImages.Tests;

public sealed class IsoImageIndexTests
{
    private readonly TestTemporaryFileService temporaryFiles = new();

    [Fact]
    public async Task GatherAsync_ReturnsFiles_AndExtractionDeletesTempFile()
    {
        using var fixture = File.OpenRead(IsoImageIndexPluginTests.FixturePath("catalog-sample.iso"));
        var queue = new IndexQueue();
        using var input = new MetadataGatheringInput
        {
            IndexSource = RequestFor(fixture, "catalog-sample.iso"),
            IndexQueue = queue
        };
        var plugin = new DiskImagesIndexPlugin(temporaryFiles);
        var target = MetadataTarget.Text("catalog-sample.iso");
        var properties = new Dictionary<string, object>();

        Assert.True(plugin.IsSupported(target, input, properties));
        var result = await plugin.GatherAsync(target, properties, input, CancellationToken.None);
        Assert.True(result.Succeeded);
        await using var set = Assert.IsType<IndexWorkItemSet>(queue.Items);
        Assert.Equal(["ROOT/DEEP/fixture.txt", "ROOT/README.md"], set.Items.Select(item => item.Name).Order());

        var item = set.Items.Single(entry => entry.Name == "ROOT/DEEP/fixture.txt");
        Assert.Equal(19, item.SizeBytes);

        var extracted = Assert.IsType<FileStream>(await item.OpenSource(CancellationToken.None));
        var tempPath = extracted.Name;
        var content = new byte[19];
        await using (extracted)
        {
            Assert.Equal(19, extracted.Length);
            await extracted.ReadExactlyAsync(content);
            Assert.NotEmpty(content);
        }

        Assert.StartsWith(Path.GetTempPath(), tempPath, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(tempPath));
    }

    [Fact]
    public async Task GetWorkItemsAsync_EntryOverLimit_IsSkipped()
    {
        using var fixture = File.OpenRead(IsoImageIndexPluginTests.FixturePath("catalog-sample.iso"));
        var plugin = new DiskImagesIndexPlugin(temporaryFiles, new DiskImageIndexLimits(MaxEntryBytes: 10));

        var set = await plugin.GetWorkItemsAsync(RequestFor(fixture, "catalog-sample.iso"));

        try
        {
            var item = Assert.Single(set.Items);
            Assert.Equal("ROOT/README.md", item.Name);
        }
        finally
        {
            await set.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetWorkItemsAsync_MaxEntries_CapsContributedItems()
    {
        using var fixture = File.OpenRead(IsoImageIndexPluginTests.FixturePath("catalog-sample.iso"));
        var plugin = new DiskImagesIndexPlugin(temporaryFiles, new DiskImageIndexLimits(MaxEntries: 1));

        var set = await plugin.GetWorkItemsAsync(RequestFor(fixture, "catalog-sample.iso"));

        try
        {
            Assert.Single(set.Items);
        }
        finally
        {
            await set.DisposeAsync();
        }
    }

    [Fact]
    public async Task GetWorkItemsAsync_NonIsoFileName_ReturnsEmptySet()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("plain text"));

        var set = await new DiskImagesIndexPlugin(temporaryFiles).GetWorkItemsAsync(RequestFor(stream, "notes.txt"));

        Assert.Empty(set.Items);
        await set.DisposeAsync();
    }

    [Fact]
    public async Task GetWorkItemsAsync_NonImageSource_ReturnsEmptySet()
    {
        using var stream = new MemoryStream(new byte[64 * 1024]);

        var set = await new DiskImagesIndexPlugin(temporaryFiles).GetWorkItemsAsync(RequestFor(stream, "notes.iso"));

        Assert.Empty(set.Items);
        await set.DisposeAsync();
    }

    [Fact]
    public async Task GetWorkItemsAsync_Cancellation_Propagates()
    {
        using var fixture = File.OpenRead(IsoImageIndexPluginTests.FixturePath("catalog-sample.iso"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new DiskImagesIndexPlugin(temporaryFiles).GetWorkItemsAsync(RequestFor(fixture, "catalog-sample.iso"),
                cancellation.Token));
    }





    [Theory]
    [InlineData("..")]
    [InlineData("folder/../escape.txt")]
    [InlineData("/absolute.txt")]
    [InlineData("C:/absolute.txt")]
    [InlineData("")]
    [InlineData("   ")]
    public void EntryPath_RejectsUnsafePaths(string path)
    {
        Assert.False(DiskImageEntryPath.IsSafeRelativePath(path));
    }

    [Theory]
    [InlineData("ROOT/DEEP/FIXTURE.TXT")]
    [InlineData("a")]
    [InlineData("folder/nested.txt")]
    public void EntryPath_AcceptsSafePaths(string path)
    {
        Assert.True(DiskImageEntryPath.IsSafeRelativePath(path));
    }

    private static IndexWorkItemRequest RequestFor(Stream stream, string fileName) => new()
    {
        FileName = fileName,
        SizeBytes = stream.Length,
        OpenSource = _ => Task.FromResult<Stream>(new NonDisposingStream(stream))
    };

    private sealed class IndexQueue : IIndexWorkItemQueue
    {
        public IndexWorkItemSet? Items { get; private set; }

        public void Enqueue(IndexWorkItemSet items) => Items = items;
    }
}
