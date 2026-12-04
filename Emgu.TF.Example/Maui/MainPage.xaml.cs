using Microsoft.Maui.Controls.Shapes;

namespace Emgu.TF.Maui.Demo
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();

            Shell.SetNavBarIsVisible(this, false);
            BackgroundColor = Theme.PageBackground;

            var rows = new List<(string Glyph, string Title, string Subtitle, Func<Page> Create)>
            {
                (Theme.GlyphSparkle, "Inception", "Recognize everyday objects in a photo",
                    () => new ModelDemoPage(
                        new InceptionModel(InceptionModel.Model.Default),
                        "Object recognition (Inception)",
                        "Classify what is in a photo",
                        Theme.GlyphSparkle,
                        "Recognizes the whole image with the original Inception model, trained on ImageNet.",
                        "space_shuttle.jpg",
                        "Recognize object")),
                (Theme.GlyphSparkle, "Flower Recognition", "Recognize flower species in a photo",
                    () => new ModelDemoPage(
                        new InceptionModel(InceptionModel.Model.Flower),
                        "Flower Recognition (Inception)",
                        "Recognize the species of a flower",
                        Theme.GlyphSparkle,
                        "Recognizes the whole image with an Inception model retrained on a flower species dataset.",
                        "tulips.jpg",
                        "Recognize flower")),
                (Theme.GlyphDetect, "People Detection", "Detect and locate people in a photo",
                    () => new ModelDemoPage(
                        new MultiboxDetectionModel(),
                        "People detection",
                        "Find and box people in a photo",
                        Theme.GlyphDetect,
                        "Detects and draws boxes around people in the photo, using the Multibox detection model.",
                        "surfers.jpg",
                        "Detect people")),
            };

            if (TfInvoke.OpHasKernel("QuantizeV2"))
            {
                rows.Add((Theme.GlyphWand, "Stylize", "Repaint a photo in a learned art style",
                    () => new ModelDemoPage(
                        new StylizeModel(),
                        "Stylize",
                        "Repaint a photo in a learned art style",
                        Theme.GlyphWand,
                        "Repaints the photo using a fast neural style transfer model.",
                        "surfers.jpg",
                        "Stylize")));
            }

            // LoadSavedModel is not available for Android.
            if (Microsoft.Maui.Devices.DeviceInfo.Platform != DevicePlatform.Android)
            {
                rows.Add((Theme.GlyphSparkle, "Resnet Object Recognition", "Recognize everyday objects with Resnet",
                    () => new ModelDemoPage(
                        new ResnetModel(),
                        "Resnet Object Recognition",
                        "Classify what is in a photo",
                        Theme.GlyphSparkle,
                        "Recognizes the whole image with a Resnet model loaded from a SavedModel bundle.",
                        "space_shuttle.jpg",
                        "Recognize object")));
            }

            var list = new VerticalStackLayout { Spacing = 0 };
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0)
                    list.Children.Add(Theme.Divider(58));
                var (glyph, title, subtitle, create) = rows[i];
                var row = new Grid
                {
                    Padding = new Thickness(0, 10),
                    ColumnSpacing = 14,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    }
                };
                row.Add(Theme.IconTile(glyph, 44, 24, 12), 0, 0);
                row.Add(new VerticalStackLayout
                {
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label { Text = title, FontFamily = Theme.TitleFont, FontSize = 17, TextColor = Theme.PrimaryText },
                        new Label { Text = subtitle, FontFamily = Theme.BodyFont, FontSize = 14, TextColor = Theme.SecondaryText }
                    }
                }, 1, 0);
                row.Add(Theme.MakeIcon(Theme.GlyphChevronRight, Theme.Chevron, 24), 2, 0);
                row.OnTap(async () => await Navigation.PushAsync(create()));
                list.Children.Add(row);
            }

            var header = new Grid
            {
                ColumnSpacing = 16,
                Margin = new Thickness(0, 12, 0, 0),
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            header.Add(new Border
            {
                WidthRequest = 64,
                HeightRequest = 64,
                BackgroundColor = Theme.CardBackground,
                Stroke = Theme.RowBorder,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(18) },
                Content = Theme.MakeIcon(Theme.GlyphWidgets, Theme.Accent, 32)
            }, 0, 0);
            header.Add(new VerticalStackLayout
            {
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label { Text = "Emgu TF", FontFamily = Theme.TitleFont, FontSize = 28, TextColor = Theme.PrimaryText, FontAutoScalingEnabled = false },
                    new Label { Text = "On-device TensorFlow demos", FontFamily = Theme.BodyFont, FontSize = 15, TextColor = Theme.SecondaryText }
                }
            }, 1, 0);
            header.Add(Theme.CircleButton(Theme.GlyphInfo, async () => await Navigation.PushAsync(new AboutPage())), 2, 0);

            Content = Theme.CenteredScroll(new VerticalStackLayout
            {
                Spacing = 16,
                Padding = new Thickness(16, 12, 16, 24),
                Children =
                {
                    header,
                    Theme.Card(new VerticalStackLayout { Spacing = 6, Children = { Theme.SectionTitle("TensorFlow Demos"), list } }, 18)
                }
            });
        }
    }
}
