using PoleSurroundV1.Web.Services;
using PoleSurroundV1.Web.ViewModels;

namespace PoleSurroundV1.Tests;

public class LabelTests
{
    [Fact]
    public void Front_and_north_share_a_label_when_the_stud_face_points_north()
    {
        var o = TestRig.Options();
        var labels = LiveViewModel.BuildLabels(FeedHub.Surround, o, o.Cameras);

        var front = Assert.Single(labels, l => l.Text.StartsWith("Front ·"));
        Assert.Equal("Front · N", front.Text);
        Assert.Equal(50, front.XPercent, 3);
        Assert.Contains(labels, l => l.Text == "E" && Math.Abs(l.XPercent - 75) < 0.01);
    }

    [Fact]
    public void Top_down_labels_put_front_at_the_top_unless_north_up()
    {
        var o = TestRig.Options();
        o.RigHeadingDeg = 45;
        var plain = LiveViewModel.BuildLabels(FeedHub.TopDown, o, o.Cameras);
        var front = Assert.Single(plain, l => l.Text == "Front" && !l.IsCamera);
        Assert.Equal(50, front.XPercent, 3);
        Assert.True(front.YPercent < 10);

        o.TopDown.NorthUp = true;
        var north = Assert.Single(LiveViewModel.BuildLabels(FeedHub.TopDown, o, o.Cameras), l => l.Text == "N");
        Assert.Equal(50, north.XPercent, 3);
        Assert.True(north.YPercent < 10);
    }
}
