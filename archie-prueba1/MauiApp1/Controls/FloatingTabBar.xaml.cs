using MauiApp1.Services;

namespace MauiApp1.Controls;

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

    public FloatingTabBar()
    {
        InitializeComponent();
        UpdateTabs(SelectedIndex);

        if (Application.Current != null)
            Application.Current.RequestedThemeChanged += OnRequestedThemeChanged;
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(() => UpdateTabs(SelectedIndex));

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
        SelectedIndex = index;

        string? route = index switch
        {
            0 => "//DashboardPage",
            1 => "//DesignPage",
            2 => "//ClientsPage",
            3 => "//MeasureARPage",
            4 => "//ProfilePage",
            _ => null
        };

        if (route != null)
            await Shell.Current.GoToAsync(route);
    }
}
