using System.Reflection;
using Microsoft.Extensions.Logging;
using SkyCD.SDK.FileSystem.Temporary;
using Xunit;

namespace SkyCD.Plugin.Metadata.DiskImages.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var assembly = Assembly.Load("SkyCD.Plugin.Metadata.DiskImages");

        Assert.NotNull(assembly.GetType(typeof(DiskImagesIndexPlugin).FullName!)?.GetConstructor([typeof(ITemporaryFileService), typeof(ILogger)]));
    }
}
