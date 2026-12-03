using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PdfForge.Models;
using PdfForge.Services;
using Microsoft.Win32;

namespace PdfForge.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly PdfService _pdfService = new();

    [ObservableProperty] private ObservableCollection<PageItem> _pages = new();
    [ObservableProperty] private PageItem? _selectedPage;
    [ObservableProperty] private BitmapSource? _previewImage;
    [ObservableProperty] private string _status = "Ready";
    [ObservableProperty] private bool _isBusy;

    public ICommand OpenCommand => new AsyncRelayCommand(OpenAsync);
    public ICommand MergeCommand => new AsyncRelayCommand(MergeAsync);
    public ICommand RotateLeftCommand => new RelayCommand(RotateLeft, CanRotate);
    public ICommand RotateRightCommand => new RelayCommand(RotateRight, CanRotate);
    public ICommand DeleteCommand => new RelayCommand(Delete, CanDelete);
    public ICommand DuplicateCommand => new RelayCommand(Duplicate, CanDelete);
    public ICommand ExtractCommand => new AsyncRelayCommand(ExtractAsync, CanExtract);
    public ICommand SaveCommand => new AsyncRelayCommand(SaveAsync, CanSave);
    public ICommand ExportImageCommand => new AsyncRelayCommand(ExportImageAsync, CanExportImage);
    public ICommand ClearCommand => new RelayCommand(Clear, CanClear);

    partial void OnSelectedPageChanged(PageItem? value)
    {
        if (value != null)
            RenderPreview(value);
        else
            PreviewImage = null;
    }

    private async Task OpenAsync()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            Multiselect = false,
            Title = "Open PDF"
        };
        if (dlg.ShowDialog() == true)
        {
            await LoadPdfAsync(dlg.FileName);
        }
    }

    private async Task MergeAsync()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            Multiselect = true,
            Title = "Merge PDFs"
        };
        if (dlg.ShowDialog() == true)
        {
            foreach (var file in dlg.FileNames)
            {
                await LoadPdfAsync(file, append: true);
            }
        }
    }

    private async Task LoadPdfAsync(string path, bool append = false)
    {
        if (!append) Pages.Clear();

        IsBusy = true;
        Status = $"Loading {Path.GetFileName(path)}...";

        try
        {
            int pageCount = _pdfService.GetPageCount(path);
            var newPages = new List<PageItem>();

            for (int i = 0; i < pageCount; i++)
            {
                newPages.Add(new PageItem(path, i));
            }

            await Task.Run(() =>
            {
                foreach (var page in newPages)
                {
                    // Render thumbnail (small)
                    var bytes = _pdfService.RenderPageToPng(page.SourcePath, page.SourcePageIndex, 72);
                    var bitmap = ByteArrayToBitmapSource(bytes);
                    bitmap.Freeze();
                    Application.Current.Dispatcher.Invoke(() => page.SetThumbnail(bitmap));
                }
            });

            foreach (var page in newPages)
                Pages.Add(page);

            Status = $"Loaded {pageCount} page(s) from {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load PDF: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Status = "Error loading PDF";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RenderPreview(PageItem page)
    {
        IsBusy = true;
        try
        {
            var bytes = _pdfService.RenderPageToPng(page.SourcePath, page.SourcePageIndex, 150);
            PreviewImage = ByteArrayToBitmapSource(bytes);
        }
        catch
        {
            PreviewImage = null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static BitmapSource ByteArrayToBitmapSource(byte[] bytes)
    {
        var stream = new MemoryStream(bytes);
        var decoder = BitmapDecoder.Create(stream,
            BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        return decoder.Frames[0];
    }

    private bool CanRotate() => SelectedPage != null;
    private void RotateLeft() { if (SelectedPage != null) SelectedPage.Rotation -= 90; OnPropertyChanged(nameof(SelectedPage)); }
    private void RotateRight() { if (SelectedPage != null) SelectedPage.Rotation += 90; OnPropertyChanged(nameof(SelectedPage)); }

    private bool CanDelete() => SelectedPage != null;
    private void Delete()
    {
        if (SelectedPage == null) return;
        var idx = Pages.IndexOf(SelectedPage);
        Pages.Remove(SelectedPage);
        SelectedPage = idx < Pages.Count ? Pages[idx] : (Pages.Count > 0 ? Pages[^1] : null);
    }

    private void Duplicate()
    {
        if (SelectedPage == null) return;
        var copy = new PageItem(SelectedPage.SourcePath, SelectedPage.SourcePageIndex)
        {
            Rotation = SelectedPage.Rotation
        };
        var idx = Pages.IndexOf(SelectedPage);
        Pages.Insert(idx + 1, copy);
        SelectedPage = copy;
    }

    private bool CanExtract() => Pages.Count > 0;
    private async Task ExtractAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            Title = "Save Extracted Pages As",
            FileName = "extracted.pdf"
        };
        if (dlg.ShowDialog() == true)
        {
            IsBusy = true;
            try
            {
                await Task.Run(() => _pdfService.Save(Pages, dlg.FileName));
                MessageBox.Show($"Extracted {Pages.Count} page(s) to {dlg.FileName}", "Done",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to extract: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    private bool CanSave() => Pages.Count > 0;
    private async Task SaveAsync()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "PDF files (*.pdf)|*.pdf",
            Title = "Save PDF As",
            FileName = "output.pdf"
        };
        if (dlg.ShowDialog() == true)
        {
            IsBusy = true;
            try
            {
                await Task.Run(() => _pdfService.Save(Pages, dlg.FileName));
                MessageBox.Show($"Saved {Pages.Count} page(s) to {dlg.FileName}", "Done",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    private bool CanExportImage() => SelectedPage != null;
    private async Task ExportImageAsync()
    {
        if (SelectedPage == null) return;

        var dlg = new SaveFileDialog
        {
            Filter = "PNG files (*.png)|*.png",
            Title = "Export Page as Image",
            FileName = $"page-{SelectedPage.SourcePageIndex + 1}.png"
        };
        if (dlg.ShowDialog() == true)
        {
            IsBusy = true;
            try
            {
                var bytes = _pdfService.RenderPageToPng(SelectedPage.SourcePath, SelectedPage.SourcePageIndex, 300);
                await File.WriteAllBytesAsync(dlg.FileName, bytes);
                MessageBox.Show($"Exported to {dlg.FileName}", "Done",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to export: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    private bool CanClear() => Pages.Count > 0;
    private void Clear()
    {
        Pages.Clear();
        SelectedPage = null;
        PreviewImage = null;
        Status = "Cleared";
    }
}
