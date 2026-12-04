//----------------------------------------------------------------------------
//  Copyright (C) 2004-2026 by EMGU Corporation. All rights reserved.
//----------------------------------------------------------------------------

using Microsoft.Maui.Controls.Shapes;

namespace Emgu.TF.Maui.Demo;

/// <summary>
/// Shared look and feel of the demo: palette, fonts, Material Symbols glyphs and small view builders,
/// matching the Emgu LiteRT MAUI demo's style.
/// </summary>
internal static class Theme
{
    // ---------- Palette ----------
    public static readonly Color PageBackground = Color.FromArgb("#EEF1F8");
    public static readonly Color CardBackground = Colors.White;
    public static readonly Color PrimaryText = Color.FromArgb("#1A1C2E");
    public static readonly Color SecondaryText = Color.FromArgb("#656B81");
    public static readonly Color Accent = Color.FromArgb("#2563EB");
    public static readonly Color RowBorder = Color.FromArgb("#ECEEF5");
    public static readonly Color TileBackground = Color.FromArgb("#E8EFFE");
    public static readonly Color ImageBackground = Color.FromArgb("#F2F2F7");
    public static readonly Color Chevron = Color.FromArgb("#C2C7D6");
    public static readonly Color Success = Color.FromArgb("#207B36");
    public static readonly Color Danger = Color.FromArgb("#D02828");

    public const string BodyFont = "InterRegular";
    public const string TitleFont = "InterSemiBold";
    public const string IconFont = "MaterialSymbols";

    // ---------- Material Symbols glyphs (the bundled font is a subset) ----------
    public const string GlyphInfo = "";
    public const string GlyphChevronLeft = "";
    public const string GlyphChevronRight = "";
    public const string GlyphCheck = "";
    public const string GlyphImage = "";
    public const string GlyphPlay = "";
    public const string GlyphCamera = "";
    public const string GlyphPets = "";
    public const string GlyphDetect = "";
    public const string GlyphSparkle = "";
    public const string GlyphWidgets = "";
    public const string GlyphText = "";
    public const string GlyphGrid = "";
    public const string GlyphWand = "";

    // A Label in the icon font, not an Image+FontImageSource: FontImageSource renders blank on this Mac Catalyst
    // build regardless of font or glyph (verified with a plain ASCII letter in a known-working font), while
    // Label text (including this icon font) renders fine everywhere.
    public static Label MakeIcon(string glyph, Color color, double size) => new Label
    {
        Text = glyph,
        FontFamily = IconFont,
        FontSize = size,
        TextColor = color,
        WidthRequest = size,
        HeightRequest = size,
        LineBreakMode = LineBreakMode.NoWrap,
        HorizontalTextAlignment = TextAlignment.Center,
        VerticalTextAlignment = TextAlignment.Center,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    public static ImageSource MakeGlyphSource(string glyph, Color color, double size) =>
        new FontImageSource { FontFamily = IconFont, Glyph = glyph, Color = color, Size = size };

    public static void OnTap(this View view, Action action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (s, e) => action();
        view.GestureRecognizers.Add(tap);
    }

    // An async tap: taps while it runs are ignored (a double tap pushed a page twice), and a failure is
    // shown instead of ending the app (an async void handler's exception does).
    public static void OnTap(this View view, Func<Task> action)
    {
        bool busy = false;
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, e) =>
        {
            if (busy)
                return;
            busy = true;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                Page page = view.Window?.Page;
                if (page != null)
                    await page.DisplayAlertAsync("Something went wrong", ex.Message, "OK");
            }
            finally
            {
                busy = false;
            }
        };
        view.GestureRecognizers.Add(tap);
    }

    public static Border Card(View content, double padding = 16) => new Border
    {
        BackgroundColor = CardBackground,
        Stroke = Colors.Transparent,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(22) },
        Padding = new Thickness(padding),
        Content = content
    };

    public static Label SectionTitle(string text) => new Label
    {
        Text = text,
        FontFamily = TitleFont,
        FontSize = 19,
        TextColor = PrimaryText,
        VerticalOptions = LayoutOptions.Center
    };

    public static Border IconTile(string glyph, double tileSize, double iconSize, double radius) => new Border
    {
        WidthRequest = tileSize,
        HeightRequest = tileSize,
        BackgroundColor = TileBackground,
        Stroke = Colors.Transparent,
        StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(radius) },
        VerticalOptions = LayoutOptions.Center,
        Content = MakeIcon(glyph, Accent, iconSize)
    };

    public static Border CircleButton(string glyph, Action onTap)
    {
        var cb = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            BackgroundColor = CardBackground,
            Stroke = RowBorder,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(22) },
            VerticalOptions = LayoutOptions.Center,
            Content = MakeIcon(glyph, PrimaryText, 22)
        };
        cb.OnTap(onTap);
        return cb;
    }

    public static Border PillButton(string glyph, string text, Action onTap)
    {
        var pill = new Border
        {
            BackgroundColor = TileBackground,
            Stroke = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(13) },
            Padding = new Thickness(14, 9),
            VerticalOptions = LayoutOptions.Center,
            Content = new HorizontalStackLayout
            {
                Spacing = 7,
                Children =
                {
                    MakeIcon(glyph, Accent, 18),
                    new Label { Text = text, FontFamily = TitleFont, FontSize = 14, TextColor = Accent, VerticalOptions = LayoutOptions.Center }
                }
            }
        };
        pill.OnTap(onTap);
        return pill;
    }

    public static Button PrimaryButton(string text, string glyph)
    {
        return new Button
        {
            Text = text,
            FontFamily = TitleFont,
            FontSize = 17,
            BackgroundColor = Accent,
            TextColor = Colors.White,
            CornerRadius = 16,
            HeightRequest = 56,
            ImageSource = MakeGlyphSource(glyph, Colors.White, 20),
            ContentLayout = new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left, 8)
        };
    }

    /// <summary>Back button, optional info button and the big title block shared by every page.</summary>
    public static View PageHeader(ContentPage page, string glyph, string title, string subtitle, bool showBack = true, bool showInfo = true)
    {
        var headerTile = new Border
        {
            WidthRequest = 64,
            HeightRequest = 64,
            BackgroundColor = CardBackground,
            Stroke = RowBorder,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(18) },
            VerticalOptions = LayoutOptions.Start,
            Content = MakeIcon(glyph, Accent, 32)
        };
        var titleStack = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label { Text = title, FontFamily = TitleFont, FontSize = 28, TextColor = PrimaryText },
                new Label { Text = subtitle, FontFamily = BodyFont, FontSize = 15, TextColor = SecondaryText, Margin = new Thickness(0, 2, 0, 0) }
            }
        };

        var topRow = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        if (showBack)
            topRow.Add(CircleButton(GlyphChevronLeft, async () => await page.Navigation.PopAsync()), 0, 0);
        if (showInfo)
            topRow.Add(CircleButton(GlyphInfo, async () => await page.Navigation.PushAsync(new AboutPage())), 2, 0);

        var headerBody = new Grid
        {
            ColumnSpacing = 16,
            Margin = new Thickness(0, 12, 0, 0),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
        };
        headerBody.Add(headerTile, 0, 0);
        headerBody.Add(titleStack, 1, 0);

        return new VerticalStackLayout { Children = { topRow, headerBody } };
    }

    /// <summary>Collapsible "About this demo" card.</summary>
    public static View AboutCard(string about)
    {
        var chevron = MakeIcon(GlyphChevronRight, SecondaryText, 22);
        var headerRow = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        headerRow.Add(new Label { Text = "About this demo", FontFamily = TitleFont, FontSize = 17, TextColor = PrimaryText, VerticalOptions = LayoutOptions.Center }, 0, 0);
        headerRow.Add(chevron, 1, 0);

        var details = new VerticalStackLayout { IsVisible = false, Margin = new Thickness(0, 12, 0, 2) };
        details.Children.Add(new Label { Text = about, FontFamily = BodyFont, FontSize = 15, TextColor = SecondaryText });

        bool expanded = false;
        headerRow.OnTap(async () =>
        {
            expanded = !expanded;
            details.IsVisible = expanded;
            await chevron.RotateToAsync(expanded ? 90 : 0, 180, Easing.CubicOut);
        });

        return Card(new VerticalStackLayout { Children = { headerRow, details } });
    }

    public static View Divider(double leftMargin = 0) =>
        new BoxView { HeightRequest = 1, Color = RowBorder, Margin = new Thickness(leftMargin, 0, 0, 0) };

    public static ScrollView CenteredScroll(VerticalStackLayout content)
    {
        content.HorizontalOptions = LayoutOptions.Center;
        var scroll = new ScrollView { Content = content };
        scroll.SizeChanged += (s, e) => content.WidthRequest = Math.Min(760, scroll.Width);
        return scroll;
    }
}

/// <summary>Full-page translucent overlay with a spinner and a message.</summary>
internal sealed class LoadingOverlay : Grid
{
    private readonly ActivityIndicator _indicator;
    private readonly Label _label;

    public LoadingOverlay()
    {
        IsVisible = false;
        BackgroundColor = Color.FromArgb("#B3EEF1F8");

        _indicator = new ActivityIndicator { IsRunning = false, Color = Theme.Accent, WidthRequest = 44, HeightRequest = 44, HorizontalOptions = LayoutOptions.Center };
        _label = new Label
        {
            Text = "Working...",
            FontFamily = Theme.BodyFont,
            FontSize = 15,
            TextColor = Theme.PrimaryText,
            HorizontalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.Center
        };
        Children.Add(new Border
        {
            BackgroundColor = Theme.CardBackground,
            Stroke = Theme.RowBorder,
            StrokeThickness = 1,
            Padding = new Thickness(28, 22),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(20) },
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = new VerticalStackLayout { Spacing = 14, WidthRequest = 260, Children = { _indicator, _label } }
        });
    }

    public void Show(string message)
    {
        _label.Text = message;
        IsVisible = true;
        _indicator.IsRunning = true;
    }

    public void Hide()
    {
        IsVisible = false;
        _indicator.IsRunning = false;
    }

    public void SetMessage(string message) => _label.Text = message;
}
