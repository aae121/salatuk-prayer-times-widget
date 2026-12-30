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

    // Customize on a widget already at Large changes no size. The host opens a new connection, hides the widget
    // and shows it again in the dialog within a second; the next hide is the dialog closing. (provider.log 23:33-23:35)
    static readonly DateTime T0 = new(2026, 12, 30, 23, 33, 37);

    [Fact]
    public void Large_widget_shown_right_after_a_new_host_connection_opens_settings() =>
        Assert.True(CustomizeSession.OpensOnShow(hostConnectedAt: T0, now: T0.AddMilliseconds(300), WidgetSize.Large, sessionFrom: null));

    [Fact]
    public void Large_widget_shown_without_a_new_connection_is_just_the_board_opening()
    {
        Assert.False(CustomizeSession.OpensOnShow(hostConnectedAt: null, now: T0, WidgetSize.Large, sessionFrom: null));
        Assert.False(CustomizeSession.OpensOnShow(hostConnectedAt: T0, now: T0.AddSeconds(10), WidgetSize.Large, sessionFrom: null));
    }

    [Theory]
    [InlineData(WidgetSize.Medium)]
    [InlineData(WidgetSize.Small)]
    public void Smaller_widgets_use_the_size_change_instead(WidgetSize pinned) =>
        Assert.False(CustomizeSession.OpensOnShow(T0, T0.AddMilliseconds(300), pinned, sessionFrom: null));

    [Fact]
    public void Hiding_closes_the_Large_dialog_but_not_the_smaller_sizes_one()
    {
        Assert.True(CustomizeSession.EndsOnHide(sessionFrom: WidgetSize.Large));
        Assert.False(CustomizeSession.EndsOnHide(sessionFrom: WidgetSize.Medium)); // ends when the size changes back
        Assert.False(CustomizeSession.EndsOnHide(sessionFrom: null));
    }

    // The host closes its Customize dialog as soon as a button in it is pressed (provider.log 23:40:23: openLocation,
    // then Deactivate in the same second). A page reached from the dialog must stay on the widget to be finished there.
    [Fact]
    public void Closing_the_dialog_on_the_first_page_goes_back_to_the_prayers() =>
        Assert.Equal(new FormState(), CustomizeSession.AfterDialog(new FormState(CustomizePage.Settings)));

    [Theory]
    [InlineData(CustomizePage.Location, null)]
    [InlineData(CustomizePage.Results, "cairo")]
    public void A_page_reached_from_the_dialog_stays_after_it_closes(CustomizePage page, string? query)
    {
        var form = new FormState(page, query);
        Assert.Equal(form, CustomizeSession.AfterDialog(form));
    }

    [Fact]
    public void The_prayers_stay_the_prayers() =>
        Assert.Equal(new FormState(), CustomizeSession.AfterDialog(new FormState()));}
