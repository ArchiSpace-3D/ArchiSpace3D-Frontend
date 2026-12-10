using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using Microsoft.Maui.Controls.Shapes;

namespace ArchiSpace3D.Helpers
{
    /// <summary>
    /// Fábrica centralizada de componentes UI dinámicos (historias de salas, tarjetas de notificación,
    /// avatares activos y filas de selector de proyecto) para eliminar código duplicado en las vistas.
    /// </summary>
    public static class UiCardFactory
    {
        public static View CreateRoomCircle(ProyectoDto proyecto, bool isActive, Action<ProyectoDto> onTap)
        {
            bool isDark = UiHelper.IsDarkTheme();
            bool tieneSala = proyecto.TieneSala;

            var ringColor = isActive
                ? Color.FromArgb("#38BDF8")
                : (tieneSala
                    ? Color.FromArgb("#0EA5E9")
                    : Color.FromArgb(isDark ? "#334155" : "#CBD5E1"));

            var grid = new Grid();
            grid.Children.Add(new Label
            {
                Text = proyecto.PrimeraLetra,
                FontSize = 22,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(isDark ? "#F8FAFC" : "#0F172A"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            });

            if (!string.IsNullOrWhiteSpace(proyecto.Imagenurl))
            {
                grid.Children.Add(new Image
                {
                    Source = proyecto.Imagenurl,
                    Aspect = Aspect.AspectFill,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                });
            }

            var innerCircle = new Border
            {
                WidthRequest = 62,
                HeightRequest = 62,
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb(isDark ? "#1E293B" : "#F1F5F9"),
                StrokeShape = new RoundRectangle { CornerRadius = 31 },
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Content = grid
            };

            var outerRing = new Border
            {
                WidthRequest = 70,
                HeightRequest = 70,
                StrokeThickness = isActive ? 3 : 1.5,
                Stroke = ringColor,
                BackgroundColor = Colors.Transparent,
                StrokeShape = new RoundRectangle { CornerRadius = 35 },
                Content = innerCircle
            };
            outerRing.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => onTap(proyecto))
            });

            var nameLabel = new Label
            {
                Text = proyecto.Nombre,
                FontSize = 11,
                FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None,
                TextColor = Color.FromArgb(isActive
                    ? (isDark ? "#FFFFFF" : "#0F172A")
                    : (isDark ? "#94A3B8" : "#64748B")),
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                WidthRequest = 72
            };

            var stack = new VerticalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, WidthRequest = 72 };
            stack.Children.Add(outerRing);
            stack.Children.Add(nameLabel);
            return stack;
        }

        public static View CreateNotificationPreviewCard(NotificacionDto notif, Action onTap)
        {
            bool isDark = UiHelper.IsDarkTheme();

            var iconBadge = new Border
            {
                WidthRequest = 38,
                HeightRequest = 38,
                BackgroundColor = notif.IconoBgColor,
                StrokeThickness = 0,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new Image
                {
                    Source = notif.IconoSvg,
                    WidthRequest = 18,
                    HeightRequest = 18,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

            var titleRow = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 6
            };

            if (notif.EsNoLeida)
            {
                titleRow.Add(new BoxView
                {
                    WidthRequest = 7,
                    HeightRequest = 7,
                    CornerRadius = 3.5,
                    Color = Color.FromArgb("#007AFF"),
                    VerticalOptions = LayoutOptions.Center
                }, 0, 0);
            }

            titleRow.Add(new Label
            {
                Text = notif.TituloLegible,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000"),
                VerticalOptions = LayoutOptions.Center
            }, 1, 0);

            titleRow.Add(new Label
            {
                Text = notif.TiempoRelativo,
                FontSize = 11,
                TextColor = Color.FromArgb("#8E8E93"),
                VerticalOptions = LayoutOptions.Center
            }, 2, 0);

            var textStack = new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center };
            textStack.Children.Add(titleRow);
            textStack.Children.Add(new Label
            {
                Text = notif.Mensaje,
                FontSize = 12,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2,
                TextColor = Color.FromArgb(isDark ? "#EBEBF5" : "#3C3C43")
            });

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star)
                },
                ColumnSpacing = 12,
                Padding = new Thickness(14, 12)
            };
            row.Add(iconBadge, 0, 0);
            row.Add(textStack, 1, 0);

            var card = new Border
            {
                BackgroundColor = Color.FromArgb(isDark ? "#1C1C1E" : "#FFFFFF"),
                Stroke = Color.FromArgb(isDark ? "#2C2C2E" : "#E5E5EA"),
                StrokeThickness = 0.8,
                Margin = new Thickness(0, 0, 0, 10),
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(16) },
                Content = row
            };
            card.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
            return card;
        }

        public static View CreateActiveUserCircle(UsuarioDto persona, Action<UsuarioDto> onTap)
        {
            bool isDark = UiHelper.IsDarkTheme();

            var grid = new Grid();
            grid.Children.Add(new Label
            {
                Text = persona.PrimeraLetra,
                FontSize = 24,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(isDark ? "#F8FAFC" : "#0F172A"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            });

            if (!string.IsNullOrWhiteSpace(persona.Avatarurl))
            {
                grid.Children.Add(new Image
                {
                    Source = persona.Avatarurl,
                    Aspect = Aspect.AspectFill,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Fill
                });
            }

            var border = new Border
            {
                WidthRequest = 70,
                HeightRequest = 70,
                BackgroundColor = Color.FromArgb(isDark ? "#1E293B" : "#E2E8F0"),
                StrokeThickness = 2,
                Stroke = Color.FromArgb("#34C759"),
                StrokeShape = new RoundRectangle { CornerRadius = 35 },
                Content = grid
            };
            border.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => onTap(persona))
            });

            var label = new Label
            {
                Text = persona.Nombre,
                FontSize = 11,
                TextColor = Color.FromArgb(isDark ? "#94A3B8" : "#64748B"),
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                WidthRequest = 70
            };

            var stack = new VerticalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, WidthRequest = 70 };
            stack.Children.Add(border);
            stack.Children.Add(label);
            return stack;
        }

        public static View CreateProjectDropdownRow(
            ProyectoDto proyecto,
            bool isActive,
            string accentHex,
            Func<ProyectoDto, Task> onSelected)
        {
            bool isDark = UiHelper.IsDarkTheme();

            var fila = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10,
                Padding = new Thickness(12, 11),
                BackgroundColor = isActive
                    ? Color.FromArgb(isDark ? "#260A84FF" : "#1A007AFF")
                    : Colors.Transparent
            };

            fila.Add(new Label
            {
                Text = proyecto.Nombre,
                FontSize = 14,
                FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None,
                TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#1F2A44"),
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                VerticalOptions = LayoutOptions.Center
            }, 0, 0);

            if (isActive)
            {
                fila.Add(new BoxView
                {
                    WidthRequest = 8,
                    HeightRequest = 8,
                    CornerRadius = 4,
                    Color = Color.FromArgb(accentHex),
                    VerticalOptions = LayoutOptions.Center
                }, 1, 0);
            }

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await onSelected(proyecto);
            fila.GestureRecognizers.Add(tap);
            return fila;
        }
    }
}
