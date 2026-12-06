using System.IO;
using PDFtoImage;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PdfForge.Models;

namespace PdfForge.Services;

/// <summary>
/// Core PDF operations: page counting, document saving, and page rendering.
/// </summary>
public class PdfService
{
    /// <summary>
    /// Returns the number of pages in a PDF file.
    /// </summary>
    public int GetPageCount(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return Conversion.GetPageCount(bytes, null);
    }

    /// <summary>
    /// Saves a collection of page items to a new PDF file, applying per-page rotations.
    /// </summary>
    public void Save(IReadOnlyList<PageItem> pages, string outputPath)
    {
        var doc = new PdfDocument();
        try
        {
            Dictionary<string, PdfDocument>? sources = null;
            try
            {
                sources = pages.Select(p => p.SourcePath).Distinct()
                    .ToDictionary(path => path, path => PdfReader.Open(path, PdfDocumentOpenMode.Import));

                foreach (var item in pages)
                {
                    var source = sources[item.SourcePath];
                    var page = source.Pages[item.SourcePageIndex];

                    if (item.Rotation != 0)
                    {
                        page.Rotate = (page.Rotate + item.Rotation) % 360;
                    }

                    doc.AddPage(page);
                }

                doc.Save(outputPath);
            }
            finally
            {
                if (sources != null)
                {
                    foreach (var s in sources.Values) s.Close();
                }
            }
        }
        finally
        {
            doc.Close();
        }
    }

    /// <summary>
    /// Renders a single PDF page to a PNG byte array at the specified DPI.
    /// </summary>
    public byte[] RenderPageToPng(string path, int pageIndex, double dpi)
    {
        var bytes = File.ReadAllBytes(path);
        using var pdfStream = new MemoryStream(bytes);
        using var outStream = new MemoryStream();
        Conversion.SavePng(outStream, pdfStream, null, pageIndex, (int)dpi, null, null,
            true, true, true, PdfRotation.Rotate0, PdfAntiAliasing.None, null);
        return outStream.ToArray();
    }
}
