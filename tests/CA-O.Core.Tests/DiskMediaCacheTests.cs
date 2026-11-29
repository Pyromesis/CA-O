using CAO.Core.Optimization;
using Xunit;

namespace CAO.Core.Tests;

[CollectionDefinition("DiskMediaCache", DisableParallelization = true)]
public sealed class DiskMediaCacheCollection { }

[Collection("DiskMediaCache")]
public sealed class DiskMediaCacheTests : IDisposable
{
    public void Dispose()
    {
        DiskMediaDetector.VolumeMediaResolverForTests = null;
        DiskMediaDetector.ClearVolumeMediaCache();
    }

    [Fact]
    public void CachedVolumeMedia_DoesNotRepeatTheSameWmiQuery()
    {
        var calls = 0;
        DiskMediaDetector.VolumeMediaResolverForTests = _ =>
        {
            calls++;
            return DiskMedia.Ssd;
        };

        var first = DiskMediaDetector.ResolveVolumeMediaCached("C:");
        var second = DiskMediaDetector.ResolveVolumeMediaCached("C:");

        Assert.Equal(DiskMedia.Ssd, first);
        Assert.Equal(DiskMedia.Ssd, second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void CachedVolumeMedia_ZeroTtlForcesFreshLookup()
    {
        var calls = 0;
        DiskMediaDetector.VolumeMediaResolverForTests = _ =>
        {
            calls++;
            return DiskMedia.Hdd;
        };

        _ = DiskMediaDetector.ResolveVolumeMediaCached("C:", TimeSpan.Zero);
        _ = DiskMediaDetector.ResolveVolumeMediaCached("C:", TimeSpan.Zero);

        Assert.Equal(2, calls);
    }
}
