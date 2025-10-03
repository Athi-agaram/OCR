using System;
using System.IO;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: dotnet run -- <pdf-file>");
            return;
        }

        string pdfPath = args[0];
        if (!File.Exists(pdfPath))
        {
            Console.WriteLine("PDF file not found: " + pdfPath);
            return;
        }

        // 1️⃣ Extract text from PDF
        string extractedText = PdfReaderUtil.ExtractText(pdfPath);

        // 2️⃣ If no text found, attempt OCR with high accuracy and table detection
        if (string.IsNullOrWhiteSpace(extractedText))
        {
            Console.WriteLine("No text found in PDF. Attempting OCR...");
            extractedText = PdfReaderUtil.ExtractTextWithOcr(pdfPath);
        }

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            Console.WriteLine("No text could be extracted from PDF or OCR.");
            return;
        }

        // 3️⃣ Save extracted text to .txt file (tables included in readable format)
        PdfReaderUtil.SaveTextToFile(pdfPath, extractedText);

        // 4️⃣ Send to Claude AI (optional)
        string? apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (!string.IsNullOrEmpty(apiKey))
        {
            var claude = new ClaudeClient(apiKey);

            string reply = "";
            int retries = 3;

            while (retries > 0)
            {
                reply = await claude.SendAsync(
                    $"Summarize this PDF:\n{extractedText}",
                    "claude-sonnet-4-20250514"
                );

                if (!reply.Contains("overloaded_error"))
                    break;

                Console.WriteLine("Claude is overloaded. Retrying in 2 seconds...");
                retries--;
                await Task.Delay(2000);
            }

            Console.WriteLine("=== Claude's Reply ===");
            Console.WriteLine(reply);
        }
    }
}
