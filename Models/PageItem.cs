using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfForge.Models;

public class PageItem : INotifyPropertyChanged
{
    private int _rotation;
    private BitmapSource? _thumbnail;

    public string SourcePath { get; }
    public int SourcePageIndex { get; }

    public int Rotation
    {
        get => _rotation;
        set
        {
            if (_rotation == value) return;
            _rotation = ((value % 360) + 360) % 360;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rotation)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Thumbnail)));
        }
    }

    public BitmapSource? Thumbnail
    {
        get
        {
            if (_thumbnail is null) return null;
            if (_rotation == 0) return _thumbnail;

            var rotated = new TransformedBitmap(_thumbnail, new RotateTransform(Rotation));
            rotated.Freeze();
            return rotated;
        }
    }

    public void SetThumbnail(BitmapSource bitmap)
    {
        _thumbnail = bitmap;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Thumbnail)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public PageItem(string sourcePath, int sourcePageIndex)
    {
        SourcePath = sourcePath;
        SourcePageIndex = sourcePageIndex;
    }
}
