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

    private bool _themeSubscribed;

    public FloatingTabBar()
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
        if (bindable is FloatingTabBar tab)
            tab.UpdateTabs((int)newValue);
    }

    private void UpdateTabs(int index)
    {
        bool isDark = UiHelper.IsDarkTheme();
        Color activeColor = isDark ? Color.FromArgb("#2C2C2E") : Color.FromArgb("#E5E5EA");

        var backgrounds = new[] { Bg0, Bg1, Bg2, Bg3, Bg4 };
        for (int i = 0; i < backgrounds.Length; i++)
        {
            if (backgrounds[i] != null)
                backgrounds[i].BackgroundColor = i == index ? activeColor : Colors.Transparent;
        }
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
