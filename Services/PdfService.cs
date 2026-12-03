using System.IO;
using PDFtoImage;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PdfForge.Models;

namespace PdfForge.Services;

public class PdfService
{
    public int GetPageCount(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return Conversion.GetPageCount(bytes, null);
    }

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
