using System.Text;
using Tensorflow;

namespace Emgu.TF.Maui.Demo
{
    public class AboutPage : ContentPage
    {
        /// <summary>
        /// Create and run a simple graph that add two numbers and returns the default session devices used.
        /// </summary>
        private static Session.Device[] GetSessionDevices()
        {
            SessionOptions so = new SessionOptions();
            if (TfInvoke.IsGoogleCudaEnabled)
            {
                Tensorflow.ConfigProto config = new Tensorflow.ConfigProto();
                config.GpuOptions = new Tensorflow.GPUOptions();
                config.GpuOptions.AllowGrowth = true;
                so.SetConfig(config.ToProtobuf());
            }
            int a = 1;
            int b = 1;
            Tensor tensorA = new Tensor(a);
            Tensor tensorB = new Tensor(b);
            Graph graph = new Graph();
            Operation opA = graph.Placeholder(DataType.Int32, null, "valA");
            Operation opB = graph.Placeholder(DataType.Int32, null, "valB");
            Operation sumOp = graph.Add(opA, opB, "sum");

            using (Session session = new Session(graph, so))
            {
                Tensor[] results = session.Run(new Output[] { opA, opB }, new Tensor[] { tensorA, tensorB },
                    new Output[] { sumOp });
                return session.ListDevices(null);
            }
        }

        public AboutPage()
        {
            Shell.SetNavBarIsVisible(this, false);
            BackgroundColor = Theme.PageBackground;

            String tensorflowVer = TfInvoke.Version;
            String log;
            Session.Device[] devices;
            using (LogListenerSink logSink = new LogListenerSink(true))
            {
                devices = GetSessionDevices();
                log = logSink.GetLog();
            }

            var versions = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    InfoRow("TensorFlow", tensorflowVer),
                    Theme.Divider(),
                    InfoRow("OS", System.Runtime.InteropServices.RuntimeInformation.OSDescription),
                    Theme.Divider(),
                    InfoRow("Framework", System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription),
                    Theme.Divider(),
                    InfoRow("Processor", System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString())
                }
            };

            var flags = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    InfoRow("CUDA enabled", TfInvoke.IsGoogleCudaEnabled.ToString()),
                    Theme.Divider(),
                    InfoRow("Built with ROCm", TfInvoke.IsBuiltWithROCm.ToString()),
                    Theme.Divider(),
                    InfoRow("Built with Nvcc", TfInvoke.IsBuiltWithNvcc.ToString()),
                    Theme.Divider(),
                    InfoRow("GPU half MatMul/Conv", TfInvoke.GpuSupportsHalfMatMulAndConv.ToString()),
                    Theme.Divider(),
                    InfoRow("MKL enabled", TfInvoke.IsMklEnabled.ToString())
                }
            };

            var deviceRows = new VerticalStackLayout { Spacing = 0 };
            for (int i = 0; i < devices.Length; i++)
            {
                if (i > 0)
                    deviceRows.Children.Add(Theme.Divider());
                deviceRows.Children.Add(InfoRow(devices[i].Type, devices[i].Name));
            }

            var links = new VerticalStackLayout
            {
                Spacing = 0,
                Children =
                {
                    NavRow(Theme.GlyphInfo, "Open-source licences", () => Navigation.PushAsync(new LicensesPage())),
                    Theme.Divider(54),
                    LinkRow(Theme.GlyphText, "TensorFlow licence", "https://github.com/tensorflow/tensorflow/blob/master/LICENSE"),
                    Theme.Divider(54),
                    LinkRow(Theme.GlyphGrid, "Visit our website", "https://www.emgu.com/wiki/index.php/Emgu_TF"),
                    Theme.Divider(54),
                    LinkRow(Theme.GlyphText, "Email support", "mailto:support@emgu.com")
                }
            };

            var logEditor = new Editor
            {
                Text = log,
                IsReadOnly = true,
                AutoSize = EditorAutoSizeOption.TextChanges,
                MaximumHeightRequest = 240,
                FontFamily = Theme.BodyFont,
                FontSize = 12,
                TextColor = Theme.SecondaryText,
                BackgroundColor = Theme.ImageBackground
            };

            var sections = new VerticalStackLayout { Spacing = 16, Padding = new Thickness(16, 12, 16, 24) };
            sections.Children.Add(Theme.PageHeader(this, Theme.GlyphInfo, "About", "Emgu TF examples", true, false));
            sections.Children.Add(Theme.Card(new VerticalStackLayout { Spacing = 8, Children = { Theme.SectionTitle("Versions"), versions } }));
            sections.Children.Add(Theme.Card(new VerticalStackLayout { Spacing = 8, Children = { Theme.SectionTitle("Capabilities"), flags } }));
            if (devices.Length > 0)
                sections.Children.Add(Theme.Card(new VerticalStackLayout { Spacing = 8, Children = { Theme.SectionTitle("Default Session Devices"), deviceRows } }));
            sections.Children.Add(Theme.Card(new VerticalStackLayout { Spacing = 8, Children = { Theme.SectionTitle("Links"), links } }));
            if (!string.IsNullOrEmpty(log))
                sections.Children.Add(Theme.Card(new VerticalStackLayout { Spacing = 8, Children = { Theme.SectionTitle("Log"), logEditor } }));

            Content = Theme.CenteredScroll(sections);
        }

        private static View InfoRow(string name, string value)
        {
            var g = new Grid
            {
                Padding = new Thickness(0, 12),
                ColumnSpacing = 16,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
            };
            g.Add(new Label { Text = name, FontFamily = Theme.BodyFont, FontSize = 16, TextColor = Theme.SecondaryText }, 0, 0);
            g.Add(new Label { Text = value, FontFamily = Theme.TitleFont, FontSize = 16, TextColor = Theme.PrimaryText, HorizontalTextAlignment = TextAlignment.End }, 1, 0);
            return g;
        }

        private static View LinkRow(string glyph, string text, string uri)
        {
            var g = new Grid
            {
                Padding = new Thickness(0, 10),
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            g.Add(Theme.IconTile(glyph, 42, 22, 11), 0, 0);
            g.Add(new Label { Text = text, FontFamily = Theme.TitleFont, FontSize = 16, TextColor = Theme.PrimaryText, VerticalOptions = LayoutOptions.Center }, 1, 0);
            g.Add(Theme.MakeIcon(Theme.GlyphChevronRight, Theme.Chevron, 22), 2, 0);
            g.OnTap(async () =>
            {
                try { await Launcher.OpenAsync(new Uri(uri)); } catch { }
            });
            return g;
        }

        private static View NavRow(string glyph, string text, Func<Task> open)
        {
            var g = new Grid
            {
                Padding = new Thickness(0, 10),
                ColumnSpacing = 12,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };
            g.Add(Theme.IconTile(glyph, 42, 22, 11), 0, 0);
            g.Add(new Label { Text = text, FontFamily = Theme.TitleFont, FontSize = 16, TextColor = Theme.PrimaryText, VerticalOptions = LayoutOptions.Center }, 1, 0);
            g.Add(Theme.MakeIcon(Theme.GlyphChevronRight, Theme.Chevron, 22), 2, 0);
            g.OnTap(async () => await open());
            return g;
        }
    }
}
