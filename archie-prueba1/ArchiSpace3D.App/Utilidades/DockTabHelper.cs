using ArchiSpace3D.Services;

namespace ArchiSpace3D.Helpers;

/// <summary>
/// Aplica el estilo unificado de dock flotante tipo cápsula (iconos limpios,
/// píldora activa sutil, avatar circular en perfil y punto de estado).
/// </summary>
public static class DockTabHelper
{
    private static readonly (string Outline, string Filled)[] IconPairs =
    {
        ("nav_home", "nav_home_filled"),
        ("nav_layers", "nav_layers_filled"),
        ("nav_clients", "nav_clients_filled"),
        ("nav_measure", "nav_measure_filled")
    };

    public static void ApplyDockAppearance(
        Border container,
        IReadOnlyList<Border> pills,
        IReadOnlyList<Image> icons,
        Border avatarRing,
        Image avatarImage,
        Label avatarInitial,
        Border profileDot,
        int selectedIndex,
        int unreadCount)
    {
        bool isDark = UiHelper.IsDarkTheme();

        Color barBg = isDark ? Color.FromArgb("#F216171B") : Color.FromArgb("#F5FFFFFF");
        Color barStroke = isDark ? Color.FromArgb("#1FFFFFFF") : Color.FromArgb("#14000000");
        Color activePillBg = isDark ? Color.FromArgb("#2A2C32") : Color.FromArgb("#EBEBF0");

        container.BackgroundColor = barBg;
        container.Stroke = barStroke;

        for (int i = 0; i < pills.Count; i++)
        {
            bool active = i == selectedIndex;
            pills[i].BackgroundColor = active ? activePillBg : Colors.Transparent;

            if (i < icons.Count && i < IconPairs.Length)
            {
                var pair = IconPairs[i];
                string baseName = active ? pair.Filled : pair.Outline;
                string suffix = isDark ? "_white" : (i == 3 && !active ? "_dark" : string.Empty);
                icons[i].Source = $"{baseName}{suffix}.svg";
                icons[i].Opacity = active ? 1.0 : 0.86;
            }
        }

        bool profileActive = selectedIndex == 4;
        avatarRing.Stroke = profileActive
            ? (isDark ? Colors.White : Color.FromArgb("#1C1C1E"))
            : (isDark ? Color.FromArgb("#3DFFFFFF") : Color.FromArgb("#29000000"));
        avatarRing.BackgroundColor = isDark ? Color.FromArgb("#2C2C2E") : Color.FromArgb("#E5E5EA");

        string? avatarUrl = UserSession.Avatarurl;
        if (!string.IsNullOrWhiteSpace(avatarUrl))
        {
            avatarImage.Source = avatarUrl;
            avatarImage.IsVisible = true;
            avatarInitial.IsVisible = false;
        }
        else
        {
            avatarImage.Source = null;
            avatarImage.IsVisible = false;
            avatarInitial.IsVisible = true;
            avatarInitial.Text = !string.IsNullOrEmpty(UserSession.Nombre)
                ? UserSession.Nombre[..1].ToUpperInvariant()
                : "A";
            avatarInitial.TextColor = isDark ? Colors.White : Color.FromArgb("#1C1C1E");
        }

        profileDot.Stroke = barBg;
        profileDot.IsVisible = unreadCount > 0;
    }
}
