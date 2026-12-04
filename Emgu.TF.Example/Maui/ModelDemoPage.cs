//----------------------------------------------------------------------------
//  Copyright (C) 2004-2026 by EMGU Corporation. All rights reserved.
//----------------------------------------------------------------------------

using System.IO;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Models;
using Emgu.CV.Util;
using Microsoft.Maui.Controls.Shapes;

namespace Emgu.TF.Maui.Demo;

/// <summary>
/// Card-style page shared by the TF demos: header, input image with a "Change Photo" sheet, a run button and a
/// result card, styled to match the Emgu LiteRT MAUI demo. Hosts any <see cref="IProcessAndRenderModel"/> directly,
/// so the existing model wrapper classes (InceptionModel, ResnetModel, StylizeModel, MultiboxDetectionModel) are
/// reused unchanged.
/// </summary>
public sealed class ModelDemoPage : ContentPage
{
    private readonly IProcessAndRenderModel _model;
    private readonly string _defaultImageFileName;
    private readonly string _idleText;

    private readonly Image _previewImage;
    private readonly Label _resultMessageLabel;
    private readonly Label _resultsCheck;
    private readonly VerticalStackLayout _emptyState;
    private readonly Label _emptyTitle;
    private readonly Label _emptySubtitle;
    private readonly Button _runButton;
    private readonly LoadingOverlay _loading;

    private Mat _currentImage;
    private bool _running;
    // The page was popped while a run was using the image and the model: they are let go of when it ends.
    private bool _releaseAfterRun;
    private bool _defaultLoaded;

    public ModelDemoPage(
        IProcessAndRenderModel model,
        string title,
        string subtitle,
        string glyph,
        string about,
        string defaultImageFileName,
        string runText,
        string idleText = "Tap the button above to analyze the image.")
    {
        _model = model;
        _defaultImageFileName = defaultImageFileName;
        _idleText = idleText;

        Title = title;
        BackgroundColor = Theme.PageBackground;
        Shell.SetNavBarIsVisible(this, false);

        // ---------- Input image card ----------
        var inputHeader = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        inputHeader.Add(Theme.SectionTitle("Input Image"), 0, 0);
        inputHeader.Add(Theme.PillButton(Theme.GlyphImage, "Change Photo", () => _ = OnChangePhotoAsync()), 1, 0);

        _previewImage = new Image { Aspect = Aspect.AspectFit, HeightRequest = 340 };
        var previewFrame = new Border
        {
            BackgroundColor = Theme.ImageBackground,
            Stroke = Theme.RowBorder,
            StrokeThickness = 1,
            Padding = new Thickness(10),
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(16) },
            Content = _previewImage
        };
        var inputCard = Theme.Card(new VerticalStackLayout { Spacing = 14, Children = { inputHeader, previewFrame } });

        // ---------- Run button ----------
        _runButton = Theme.PrimaryButton(runText, Theme.GlyphPlay);
        _runButton.Clicked += OnRunClicked;

        // ---------- Result card ----------
        _resultsCheck = Theme.MakeIcon(Theme.GlyphCheck, Theme.Success, 18);
        _resultsCheck.IsVisible = false;
        var resultsHeader = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        resultsHeader.Add(Theme.SectionTitle("Result"), 0, 0);
        resultsHeader.Add(_resultsCheck, 1, 0);

        _emptyTitle = new Label { Text = "Nothing yet", FontFamily = Theme.TitleFont, FontSize = 15, TextColor = Theme.PrimaryText, HorizontalTextAlignment = TextAlignment.Center };
        _emptySubtitle = new Label { Text = _idleText, FontFamily = Theme.BodyFont, FontSize = 13, TextColor = Theme.SecondaryText, HorizontalTextAlignment = TextAlignment.Center };
        _emptyState = new VerticalStackLayout
        {
            Spacing = 6,
            Padding = new Thickness(0, 18, 0, 8),
            HorizontalOptions = LayoutOptions.Center,
            Children = { Theme.MakeIcon(Theme.GlyphImage, Theme.Chevron, 40), _emptyTitle, _emptySubtitle }
        };
        _resultMessageLabel = new Label { Text = "", FontFamily = Theme.BodyFont, FontSize = 16, TextColor = Theme.PrimaryText, IsVisible = false };
        var resultsCard = Theme.Card(new VerticalStackLayout { Spacing = 12, Children = { resultsHeader, _emptyState, _resultMessageLabel } });

        // ---------- Page content ----------
        var content = new VerticalStackLayout { Spacing = 18, Padding = new Thickness(20, 16, 20, 28) };
        content.Children.Add(Theme.PageHeader(this, glyph, title, subtitle));
        content.Children.Add(inputCard);
        content.Children.Add(_runButton);
        content.Children.Add(resultsCard);
        content.Children.Add(Theme.AboutCard(about));

        _loading = new LoadingOverlay();

        content.HorizontalOptions = LayoutOptions.Center;
        var scroll = new ScrollView { Content = content };
        scroll.SizeChanged += (s, e) => content.WidthRequest = Math.Min(760, scroll.Width);
        Content = new Grid { Children = { scroll, _loading } };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_defaultLoaded)
        {
            _defaultLoaded = true;
            Mat m = await LoadDefaultAsync();
            if (m != null)
                SetCurrentImage(m);
        }
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        if (!Navigation.NavigationStack.Contains(this) && !Navigation.ModalStack.Contains(this))
        {
            // A run still reads the image and the model on a background thread: OnRunClicked lets go of them when it ends.
            if (_running)
                _releaseAfterRun = true;
            else
                ReleaseImageAndModel();
        }
    }

    private void ReleaseImageAndModel()
    {
        _currentImage?.Dispose();
        _currentImage = null;
        _model.Clear();
    }

    // ---------- Image sources ----------

    private async Task<Mat> LoadDefaultAsync()
    {
        try
        {
            using Stream stream = await FileSystem.OpenAppPackageFileAsync(_defaultImageFileName);
            using MemoryStream ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            Mat m = new Mat();
            CvInvoke.Imdecode(ms.ToArray(), ImreadModes.ColorBgr, m);
            if (m.IsEmpty)
            {
                m.Dispose();
                await DisplayAlertAsync("Photo", _defaultImageFileName + " could not be read as an image.", "OK");
                return null;
            }
            return m;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Could not load " + _defaultImageFileName, ex.Message, "OK");
            return null;
        }
    }

    private async Task OnChangePhotoAsync()
    {
        if (_running)
            return;

        var options = new List<string> { "Default", "Photo Library" };
        // MediaPicker.Default.IsCaptureSupported only checks the platform's capability, not a real camera device,
        // so it never opens a capture session - unlike Emgu.CV's ButtonTextImagePage, this cannot crash via TCC.
        if (MediaPicker.Default.IsCaptureSupported)
            options.Add("Photo from Camera");

        string action = await DisplayActionSheetAsync("Use Image from", "Cancel", null, options.ToArray());
        if (string.IsNullOrEmpty(action) || action == "Cancel" || _running)
            return;

        try
        {
            if (action == "Default")
            {
                Mat sm = await LoadDefaultAsync();
                if (sm != null)
                    SetCurrentImage(sm);
                return;
            }

            FileResult file = action == "Photo from Camera"
                ? await MediaPicker.Default.CapturePhotoAsync()
                : (await MediaPicker.Default.PickPhotosAsync())?.FirstOrDefault();
            if (file == null)
                return;

            _loading.Show("Loading photo...");
            using Stream stream = await file.OpenReadAsync();
            using MemoryStream ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            Mat m = new Mat();
            CvInvoke.Imdecode(ms.ToArray(), ImreadModes.ColorBgr, m);
            _loading.Hide();
            if (m.IsEmpty)
            {
                m.Dispose();
                await DisplayAlertAsync("Photo", "That file could not be read as an image.", "OK");
                return;
            }
            SetCurrentImage(m);
        }
        catch (Exception ex)
        {
            _loading.Hide();
            await DisplayAlertAsync("Could not load photo", ex.Message, "OK");
        }
    }

    private void SetCurrentImage(Mat image)
    {
        _currentImage?.Dispose();
        _currentImage = image;
        _previewImage.Source = ToImageSource(image);
        ResetResults();
    }

    private void ResetResults()
    {
        _resultMessageLabel.Text = "";
        _resultMessageLabel.IsVisible = false;
        _resultsCheck.IsVisible = false;
        _emptyState.IsVisible = true;
        _emptyTitle.Text = "Nothing yet";
        _emptySubtitle.Text = _idleText;
    }

    private static ImageSource ToImageSource(Mat m)
    {
        using VectorOfByte buf = new VectorOfByte();
        CvInvoke.Imencode(".png", m, buf);
        byte[] png = buf.ToArray();
        return ImageSource.FromStream(() => new MemoryStream(png));
    }

    // ---------- Running ----------

    private void OnDownloadProgress(long? totalBytesToReceive, long bytesReceived, double? progressPercentage)
    {
        string msg = totalBytesToReceive.HasValue && totalBytesToReceive.Value > 0
            ? $"Downloading AI model...\n{bytesReceived / (1024 * 1024)} of {totalBytesToReceive.Value / (1024 * 1024)} MB ({(int)(progressPercentage ?? 0)}%)"
            : $"Downloading AI model...\n{bytesReceived / (1024 * 1024)} MB";
        MainThread.BeginInvokeOnMainThread(() => _loading.SetMessage(msg));
    }

    private async void OnRunClicked(object sender, EventArgs e)
    {
        if (_running || _currentImage == null)
            return;

        _running = true;
        _runButton.IsEnabled = false;
        _loading.Show("Preparing...");
        Mat render = null;
        try
        {
            if (!_model.Initialized)
            {
                await _model.Init(OnDownloadProgress, null);
                if (!_model.Initialized)
                    throw new Exception("Failed to initialize the model.");
            }

            _loading.SetMessage("Processing...");
            Mat input = _currentImage;
            string message = await Task.Run(() =>
            {
                Mat r = new Mat();
                using (InputArray ia = input.GetInputArray())
                    ia.CopyTo(r);
                string msg = _model.ProcessAndRender(input, r);
                render = r;
                return msg;
            });

            if (_releaseAfterRun)
            {
                render?.Dispose();
                return;
            }

            if (render != null)
            {
                using (render)
                    _previewImage.Source = ToImageSource(render);
                render = null;
            }

            _emptyState.IsVisible = false;
            _resultMessageLabel.Text = message;
            _resultMessageLabel.IsVisible = !string.IsNullOrEmpty(message);
            _resultsCheck.IsVisible = !string.IsNullOrEmpty(message);

            if (string.IsNullOrEmpty(message))
            {
                _emptyState.IsVisible = true;
                _emptyTitle.Text = "Nothing found";
                _emptySubtitle.Text = "Try a different photo.";
            }
        }
        catch (Exception ex)
        {
            render?.Dispose();
            _resultMessageLabel.IsVisible = false;
            _resultsCheck.IsVisible = false;
            _emptyState.IsVisible = true;
            _emptyTitle.Text = "Something went wrong";
            _emptySubtitle.Text = ex.Message;
        }
        finally
        {
            _running = false;
            _runButton.IsEnabled = true;
            _loading.Hide();
            if (_releaseAfterRun)
            {
                _releaseAfterRun = false;
                ReleaseImageAndModel();
            }
        }
    }
}
