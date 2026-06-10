using DesktopCanvas.Core;

namespace DesktopCanvas.Core.Tests;

public sealed class CanvasLayoutServiceTests
{
    [Fact]
    public void Move_SnapsToScreenLeft_WhenWithinThreshold()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());
        var result = service.Move(
            movingId: Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            proposed: new CanvasRect(7, 40, 100, 100),
            workspace: new CanvasRect(0, 0, 800, 600),
            existing: []);

        Assert.Equal(0, result.X);
        Assert.Equal(40, result.Y);
    }

    [Fact]
    public void Move_SnapsToOtherCanvasRightEdge_WhenWithinThreshold()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Move(
            movingId,
            new CanvasRect(208, 20, 100, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(10, 20, 200, 120))]);

        Assert.Equal(210, result.X);
    }

    [Fact]
    public void Move_ClampsInsideWorkspace()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Move(
            Guid.NewGuid(),
            new CanvasRect(760, 560, 100, 100),
            new CanvasRect(0, 0, 800, 600),
            []);

        Assert.Equal(700, result.X);
        Assert.Equal(500, result.Y);
    }

    [Fact]
    public void Move_PreventsOverlapByStoppingAtNearestLegalLeftPosition()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Move(
            movingId,
            new CanvasRect(160, 100, 100, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(200, 100, 100, 100))]);

        Assert.Equal(100, result.X);
        Assert.Equal(100, result.Y);
    }

    [Fact]
    public void Move_WhenAdjacentPositionsAreBlocked_ChoosesNonOverlappingFallback()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());
        var workspace = new CanvasRect(0, 0, 500, 500);
        CanvasLayoutItem[] existing =
        [
            new(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), new CanvasRect(200, 200, 100, 100)),
            new(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"), new CanvasRect(90, 210, 110, 100)),
            new(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"), new CanvasRect(310, 210, 90, 100)),
            new(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"), new CanvasRect(210, 90, 100, 110)),
            new(Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"), new CanvasRect(210, 310, 100, 90))
        ];

        var result = service.Move(
            movingId,
            new CanvasRect(210, 210, 100, 100),
            workspace,
            existing);

        Assert.All(existing, item => Assert.False(result.Intersects(item.Rect)));
        Assert.True(result.Left >= workspace.Left);
        Assert.True(result.Top >= workspace.Top);
        Assert.True(result.Right <= workspace.Right);
        Assert.True(result.Bottom <= workspace.Bottom);
    }

    [Fact]
    public void Resize_EnforcesMinimumSize()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            Guid.NewGuid(),
            new CanvasRect(50, 50, 320, 200),
            new CanvasRect(50, 50, 80, 40),
            new CanvasRect(0, 0, 800, 600),
            []);

        Assert.Equal(160, result.Width);
        Assert.Equal(100, result.Height);
    }

    [Fact]
    public void Resize_FromLeft_ClampsAtWorkspaceLeftAndPreservesRightEdge()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            Guid.NewGuid(),
            new CanvasRect(300, 10, 180, 100),
            new CanvasRect(-50, 10, 530, 100),
            new CanvasRect(0, 0, 800, 600),
            []);

        Assert.Equal(0, result.X);
        Assert.Equal(480, result.Width);
    }

    [Fact]
    public void Resize_FromTop_ClampsAtWorkspaceTopAndPreservesBottomEdge()
    {
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            Guid.NewGuid(),
            new CanvasRect(20, 250, 160, 160),
            new CanvasRect(20, -40, 160, 450),
            new CanvasRect(0, 0, 800, 600),
            []);

        Assert.Equal(0, result.Y);
        Assert.Equal(410, result.Height);
    }

    [Fact]
    public void Resize_StopsBeforeOverlappingOtherCanvas()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            movingId,
            new CanvasRect(10, 10, 160, 100),
            new CanvasRect(10, 10, 260, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(220, 10, 100, 100))]);

        Assert.Equal(210, result.Width);
    }

    [Fact]
    public void Resize_FromLeft_StopsBeforeOverlappingOtherCanvas()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.Resize(
            movingId,
            new CanvasRect(300, 10, 180, 100),
            new CanvasRect(180, 10, 300, 100),
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(80, 10, 120, 100))]);

        Assert.Equal(210, result.X);
        Assert.Equal(270, result.Width);
    }

    [Fact]
    public void ScaleProportionally_StopsAtWorkspaceBoundsWithoutDistortingAspectRatio()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.ScaleProportionally(
            movingId,
            new CanvasRect(50, 40, 320, 200),
            requestedScale: 3,
            new CanvasRect(0, 0, 600, 360),
            []);

        Assert.Equal(512, result.Width, precision: 6);
        Assert.Equal(320, result.Height, precision: 6);
        Assert.Equal(50, result.X);
        Assert.Equal(40, result.Y);
    }

    [Fact]
    public void ScaleProportionally_StopsBeforeOverlappingOtherCanvas()
    {
        var movingId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var service = new CanvasLayoutService(new CanvasLayoutOptions());

        var result = service.ScaleProportionally(
            movingId,
            new CanvasRect(20, 20, 200, 100),
            requestedScale: 2,
            new CanvasRect(0, 0, 800, 600),
            [new CanvasLayoutItem(otherId, new CanvasRect(330, 40, 120, 80))]);

        Assert.Equal(310, result.Width, precision: 6);
        Assert.Equal(155, result.Height, precision: 6);
        Assert.Equal(20, result.X);
        Assert.Equal(20, result.Y);
    }
}
