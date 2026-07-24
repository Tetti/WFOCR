using System.Drawing;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace WFOCR;

public class MainForm : Form
{
    private readonly Button btnOpen = new() { Text = "Open Image...", AutoSize = true };
    private readonly Label lblHint = new() { Text = "Drag & drop an image anywhere in the window", AutoSize = true };
    private readonly PictureBox pic = new()
    {
        Dock = DockStyle.Fill,
        SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.Black
    };
    private readonly TextBox txtResult = new()
    {
        Dock = DockStyle.Bottom,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        Height = 180
    };

    private Image? _currentImage;
    private List<RectangleF> _ocrLineRects = new();

    public MainForm()
    {
        Text = "WinForms OCR (Drag & Drop + Bounding Boxes)";
        Width = 1100;
        Height = 800;

        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        topPanel.Controls.Add(btnOpen);
        topPanel.Controls.Add(lblHint);

        Controls.Add(pic);
        Controls.Add(topPanel);
        Controls.Add(txtResult);

        btnOpen.Click += async (_, _) => await OpenImageAndRunOcrAsync();

        AllowDrop = true;
        pic.AllowDrop = true;

        DragEnter += OnDragEnterFile;
        pic.DragEnter += OnDragEnterFile;

        DragDrop += async (_, e) => await OnDragDropFileAsync(e);
        pic.DragDrop += async (_, e) => await OnDragDropFileAsync(e);

        pic.Paint += Pic_Paint;
        pic.Resize += (_, _) => pic.Invalidate();
    }

    private void OnDragEnterFile(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            e.Effect = DragDropEffects.Copy;
        else
            e.Effect = DragDropEffects.None;
    }

    private async Task OnDragDropFileAsync(DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0)
            return;

        var file = files[0];
        if (!IsImageFile(file))
        {
            MessageBox.Show("Please drop a supported image file.");
            return;
        }

        await LoadAndRecognizeAsync(file);
    }

    private async Task OpenImageAndRunOcrAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif;*.webp"
        };
        if (ofd.ShowDialog() != DialogResult.OK) return;

        await LoadAndRecognizeAsync(ofd.FileName);
    }

    private async Task LoadAndRecognizeAsync(string path)
    {
        txtResult.Text = "Recognizing...";
        _ocrLineRects.Clear();

        _currentImage?.Dispose();
        _currentImage = Image.FromFile(path);

        pic.Image?.Dispose();
        pic.Image = (Image)_currentImage.Clone();

        try
        {
            var (text, lineRects) = await RecognizeTextAndLinesAsync(path);
            _ocrLineRects = lineRects.ToList();

            txtResult.Text = string.IsNullOrWhiteSpace(text) ? "(No text found)" : text;
        }
        catch (Exception ex)
        {
            txtResult.Text = "OCR error: " + ex.Message;
        }

        pic.Invalidate();
    }

    private static bool IsImageFile(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".tif" or ".tiff" or ".gif" or ".webp";
    }

    private static async Task<(string Text, IReadOnlyList<RectangleF> LineRects)> RecognizeTextAndLinesAsync(string filePath)
    {
        byte[] bytes = await File.ReadAllBytesAsync(filePath);

        using var ras = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(ras.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(bytes);
            await writer.StoreAsync();
            await writer.FlushAsync();
        }
        ras.Seek(0);

        var decoder = await BitmapDecoder.CreateAsync(ras);
        var bitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied);

        var engine = OcrEngine.TryCreateFromUserProfileLanguages()
                     ?? throw new InvalidOperationException("Unable to create OCR engine.");

        var result = await engine.RecognizeAsync(bitmap);

        var rects = new List<RectangleF>();
        foreach (var line in result.Lines)
        {
            var r = line.BoundingRect;
            rects.Add(new RectangleF((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height));
        }

        return (result.Text ?? string.Empty, rects);
    }

    private void Pic_Paint(object? sender, PaintEventArgs e)
    {
        if (pic.Image == null || _ocrLineRects.Count == 0)
            return;

        var imgRect = GetImageDisplayRectangle(pic);

        float scaleX = imgRect.Width / (float)pic.Image.Width;
        float scaleY = imgRect.Height / (float)pic.Image.Height;

        using var pen = new Pen(Color.Lime, 2f);
        using var brush = new SolidBrush(Color.FromArgb(40, Color.Lime));

        foreach (var r in _ocrLineRects)
        {
            var rr = new RectangleF(
                imgRect.X + r.X * scaleX,
                imgRect.Y + r.Y * scaleY,
                r.Width * scaleX,
                r.Height * scaleY);

            e.Graphics.FillRectangle(brush, rr);
            e.Graphics.DrawRectangle(pen, rr.X, rr.Y, rr.Width, rr.Height);
        }
    }

    private static Rectangle GetImageDisplayRectangle(PictureBox pb)
    {
        if (pb.Image == null) return Rectangle.Empty;

        float imageAspect = pb.Image.Width / (float)pb.Image.Height;
        float boxAspect = pb.ClientSize.Width / (float)pb.ClientSize.Height;

        if (imageAspect > boxAspect)
        {
            int width = pb.ClientSize.Width;
            int height = (int)(width / imageAspect);
            int y = (pb.ClientSize.Height - height) / 2;
            return new Rectangle(0, y, width, height);
        }
        else
        {
            int height = pb.ClientSize.Height;
            int width = (int)(height * imageAspect);
            int x = (pb.ClientSize.Width - width) / 2;
            return new Rectangle(x, 0, width, height);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _currentImage?.Dispose();
            pic.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
