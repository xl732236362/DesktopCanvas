using DesktopCanvas.Core;

namespace DesktopCanvas.Core.Tests;

public sealed class SingleInstanceGuardTests
{
    [Fact]
    public void TryAcquire_WhenInstanceAlreadyOwnsMutex_ReturnsFalse()
    {
        var mutexName = $"DesktopCanvasTests-{Guid.NewGuid():N}";
        using var first = SingleInstanceGuard.TryAcquire(mutexName);
        using var second = SingleInstanceGuard.TryAcquire(mutexName);

        Assert.True(first.HasHandle);
        Assert.False(second.HasHandle);
    }

    [Fact]
    public void TryAcquire_AfterFirstInstanceDisposed_ReturnsTrue()
    {
        var mutexName = $"DesktopCanvasTests-{Guid.NewGuid():N}";
        using (var first = SingleInstanceGuard.TryAcquire(mutexName))
        {
            Assert.True(first.HasHandle);
        }

        using var second = SingleInstanceGuard.TryAcquire(mutexName);

        Assert.True(second.HasHandle);
    }
}
