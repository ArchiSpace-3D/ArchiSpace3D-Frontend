using ArchiSpace3D.Helpers;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Controls;

public partial class FloatingTabBar : ContentView
{
    public static readonly BindableProperty SelectedIndexProperty =
        BindableProperty.Create(nameof(SelectedIndex), typeof(int), typeof(FloatingTabBar), 0,
            propertyChanged: OnSelectedIndexChanged);

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    private bool _subscribed;

    public FloatingTabBar()
    {
        InitializeComponent();
        UpdateTabs(SelectedIndex);

        Loaded += OnControlLoaded;
        Unloaded += OnControlUnloaded;
    }

    private void OnControlLoaded(object? sender, EventArgs e)
    {
        if (!_subscribed)
        {
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged += OnStateChanged;
            NotificationSyncService.UnreadCountUpdated += OnUnreadCountUpdated;
            _subscribed = true;
        }
        UpdateTabs(SelectedIndex);
    }

    private void OnControlUnloaded(object? sender, EventArgs e)
    {
        if (_subscribed)
        {
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnStateChanged;
            NotificationSyncService.UnreadCountUpdated -= OnUnreadCountUpdated;
            _subscribed = false;
        }
    }

    private void OnStateChanged(object? sender, AppThemeChangedEventArgs e) =>
        RefreshOnMainThread();

    private void OnUnreadCountUpdated(int _) =>
        RefreshOnMainThread();

    private void RefreshOnMainThread()
    {
        if (Handler == null) return;
        MainThread.BeginInvokeOnMainThread(() => UpdateTabs(SelectedIndex));
    }

    private static void OnSelectedIndexChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is FloatingTabBar tab)
            tab.UpdateTabs((int)newValue);
    }

    private void UpdateTabs(int index)
    {
        DockTabHelper.ApplyDockAppearance(
            DockContainer,
            new[] { Bg0, Bg1, Bg2, Bg3, Bg4 },
            new[] { Icon0, Icon1, Icon2, Icon3 },
            AvatarRing,
            AvatarImage,
            AvatarInitialLabel,
            ProfileDot,
            index,
            NotificationSyncService.LastUnreadCount);
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string s || !int.TryParse(s, out int index)) return;
        if (index == SelectedIndex) return;

        UiHelper.HapticClick();

        string? route = index switch
        {
            0 => "//DashboardPage",
            1 => "//DesignPage",
            2 => "//ClientsPage",
            3 => "//MeasureARPage",
            4 => "//ProfilePage",
            _ => null
        };

        if (route != null && Shell.Current != null)
            await Shell.Current.GoToAsync(route);
    }
}
