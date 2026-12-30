using PrayerCore;

namespace PrayerCore.Tests;

/// <summary>
/// On this Widgets host, "Customize widget" never calls OnCustomizationRequested. It hides the pinned widget,
/// shows it at Large in a dialog (size change arrives with active=false) and changes it back when the dialog
/// closes. An ordinary resize to Large arrives with active=true. The hidden Large opens the settings.
/// </summary>
public class CustomizeSessionTests
{
    [Theory]
    [InlineData(WidgetSize.Medium)]
    [InlineData(WidgetSize.Small)]
    public void Customize_dialog_opens_settings(WidgetSize pinned)
    {
        var r = CustomizeSession.OnSizeChanged(pinned, null, WidgetSize.Large, shownOnBoard: false);
        Assert.Equal((pinned, (WidgetSize?)pinned, SessionChange.Started), (r.Pinned, r.SessionFrom, r.Change));
    }

    [Fact]
    public void Resizing_to_large_on_the_board_is_just_a_resize()
    {
        var r = CustomizeSession.OnSizeChanged(WidgetSize.Medium, null, WidgetSize.Large, shownOnBoard: true);
        Assert.Equal((WidgetSize.Large, (WidgetSize?)null, SessionChange.None), (r.Pinned, r.SessionFrom, r.Change));
    }

    [Fact]
    public void Closing_the_dialog_closes_settings()
    {
        var r = CustomizeSession.OnSizeChanged(WidgetSize.Medium, WidgetSize.Medium, WidgetSize.Medium, shownOnBoard: true);
        Assert.Equal((WidgetSize.Medium, (WidgetSize?)null, SessionChange.Ended), (r.Pinned, r.SessionFrom, r.Change));
    }

    [Fact]
    public void A_different_size_during_a_session_ends_it_and_becomes_the_pinned_size()
    {
        var r = CustomizeSession.OnSizeChanged(WidgetSize.Medium, WidgetSize.Medium, WidgetSize.Small, shownOnBoard: true);
        Assert.Equal((WidgetSize.Small, (WidgetSize?)null, SessionChange.Ended), (r.Pinned, r.SessionFrom, r.Change));
    }

    [Theory]
    [InlineData(WidgetSize.Medium, WidgetSize.Small, true)]
    [InlineData(WidgetSize.Small, WidgetSize.Medium, false)]
    [InlineData(WidgetSize.Large, WidgetSize.Medium, true)]
    [InlineData(WidgetSize.Large, WidgetSize.Large, false)]
    public void Other_changes_just_set_the_pinned_size(WidgetSize pinned, WidgetSize to, bool shown)
    {
        var r = CustomizeSession.OnSizeChanged(pinned, null, to, shown);
        Assert.Equal((to, (WidgetSize?)null, SessionChange.None), (r.Pinned, r.SessionFrom, r.Change));
    }

    [Fact]
    public void Large_again_during_a_session_changes_nothing()
    {
        var r = CustomizeSession.OnSizeChanged(WidgetSize.Medium, WidgetSize.Medium, WidgetSize.Large, shownOnBoard: true);
        Assert.Equal((WidgetSize.Medium, (WidgetSize?)WidgetSize.Medium, SessionChange.None), (r.Pinned, r.SessionFrom, r.Change));
    }
}
