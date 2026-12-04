using ArchiSpace3D.Services;

namespace ArchiSpace3D.Controls;

public partial class ArchitectTabBar : ContentView
{
    public static readonly BindableProperty SelectedIndexProperty =
        BindableProperty.Create(nameof(SelectedIndex), typeof(int), typeof(ArchitectTabBar), 0,
            propertyChanged: OnSelectedIndexChanged);

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    private bool _themeSubscribed;

    public ArchitectTabBar()
    {
        InitializeComponent();
        UpdateTabs(SelectedIndex);

        Loaded += OnControlLoaded;
        Unloaded += OnControlUnloaded;
    }

    private void OnControlLoaded(object? sender, EventArgs e)
    {
        if (!_themeSubscribed && Application.Current != null)
        {
            Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
            _themeSubscribed = true;
        }
        UpdateTabs(SelectedIndex);
    }

    private void OnControlUnloaded(object? sender, EventArgs e)
    {
        if (_themeSubscribed && Application.Current != null)
        {
            Application.Current.RequestedThemeChanged -= OnRequestedThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (Handler == null) return;
        MainThread.BeginInvokeOnMainThread(() => UpdateTabs(SelectedIndex));
    }

    private static void OnSelectedIndexChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is ArchitectTabBar bar)
            bar.UpdateTabs((int)newValue);
    }

    private void UpdateTabs(int index)
    {
        bool isDark = UiHelper.IsDarkTheme();

        Color activeBg = isDark ? Color.FromArgb("#260A84FF") : Color.FromArgb("#1A007AFF");
        Color activeText = isDark ? Color.FromArgb("#0A84FF") : Color.FromArgb("#007AFF");
        Color inactiveText = isDark ? Color.FromArgb("#8E8E93") : Color.FromArgb("#6E6E73");

        var pills = new[] { Pill0, Pill1, Pill2, Pill3, Pill4 };
        var labels = new[] { Label0, Label1, Label2, Label3, Label4 };
        var icons = new[] { Icon0, Icon1, Icon2, Icon3, Icon4 };

        for (int i = 0; i < pills.Length; i++)
        {
            bool active = i == index;
            if (pills[i] != null) pills[i].BackgroundColor = active ? activeBg : Colors.Transparent;
            if (labels[i] != null) labels[i].TextColor = active ? activeText : inactiveText;
            if (icons[i] != null) icons[i].Opacity = active ? 1.0 : 0.62;
        }
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string s || !int.TryParse(s, out int index)) return;
        if (index == SelectedIndex) return;

        UiHelper.HapticClick();

        string? route = index switch
        {
            0 => "//ArchitectDashboardPage",
            1 => "//ArchitectDesignPage",
            2 => "//ArchitectClientsPage",
            3 => "//ArchitectMeasurePage",
            4 => "//ArchitectProfilePage",
            _ => null
        };

        if (route != null && Shell.Current != null)
            await Shell.Current.GoToAsync(route);
    }
}
