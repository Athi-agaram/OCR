using System.Text;
using UglyToad.PdfPig;
using Tesseract;
using ImageMagick;
using System.IO;

public static class PdfReaderUtil
{
    // Extract text from normal PDFs
    public static string ExtractText(string pdfPath)
    {
        var sb = new StringBuilder();
        using (var document = PdfDocument.Open(pdfPath))
        {
            foreach (var page in document.GetPages())
            {
                if (!string.IsNullOrWhiteSpace(page.Text))
                    sb.AppendLine(page.Text);
            }
        }
        return sb.ToString();
    }

    // Convert PDF to images and run OCR on each page (high accuracy)
    public static string ExtractTextWithOcr(string pdfPath)
    {
        var sb = new StringBuilder();

        using (var images = new MagickImageCollection())
        {
            var readSettings = new MagickReadSettings
            {
                Density = new Density(450, 450), // higher DPI
            };
            images.Read(pdfPath, readSettings);

            using var engine = new TesseractEngine(@"./tessdata", "eng", EngineMode.LstmOnly);

            foreach (var img in images)
            {
                // Preprocess: grayscale + sharpen + contrast
                img.ColorType = ColorType.Grayscale;
                img.Contrast();
                img.Sharpen();

                using var memoryStream = new MemoryStream();
                img.Format = MagickFormat.Png;
                img.Write(memoryStream);
                memoryStream.Position = 0;

                using var pix = Pix.LoadFromMemory(memoryStream.ToArray());

                // PageSegMode.Auto for better layout recognition
                using var page = engine.Process(pix, PageSegMode.Auto);

                // Get plain text (line by line)
                string pageText = page.GetText();

                // Optional: simple table formatting
                // Replace multiple spaces with tabs for rough columns
                string formattedText = System.Text.RegularExpressions.Regex.Replace(pageText, @" {2,}", "\t");

                sb.AppendLine(formattedText);
                sb.AppendLine("\n\n"); // separate pages
            }
        }

        return sb.ToString();
    }

    // Save extracted text to a .txt file
    public static void SaveTextToFile(string originalPdfPath, string text)
    {
        string txtPath = Path.ChangeExtension(originalPdfPath, ".txt");
        File.WriteAllText(txtPath, text);
        Console.WriteLine($"Extracted text saved to: {txtPath}");
    }
}
