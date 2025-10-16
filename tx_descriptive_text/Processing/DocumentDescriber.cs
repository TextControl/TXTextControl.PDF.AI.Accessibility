using System;
using System.Text;
using System.Threading.Tasks;
using TXTextControl;
using TXTextControl.Accessibility.OpenAI;
using TXTextControl.Accessibility.Processing;
using static System.Net.Mime.MediaTypeNames;

namespace TXTextControl.Accessibility.Processing;

public class DocumentDescriber
{
    private readonly OpenAIClient _ai;

    public DocumentDescriber(OpenAIClient ai) => _ai = ai;

    public async Task AddDescriptiveTextAsync(string inputDocxPath, string outputPdfAPath)
    {
        using var tx = new ServerTextControl();

        tx.Create();
        tx.Load(inputDocxPath, StreamType.WordprocessingML);

        // Ensure images have names
        foreach (Image image in tx.Images)
        {
            if (string.IsNullOrWhiteSpace(image.Name))
                image.Name = "image_" + Guid.NewGuid().ToString("N");
        }

        // Export full document to HTML and extract embedded images as data URIs
        tx.Save(out string html, StringStreamType.HTMLFormat);
        var images = ImageExtractor.GetImageBase64Strings(html);

        // Describe images and set DescriptiveText
        foreach (var imgData in images)
        {
            byte[] imageBytes = Convert.FromBase64String(imgData.Base64Content);
            string hint = !string.IsNullOrWhiteSpace(imgData.Name)
                ? $"The image is named '{imgData.Name}'."
                : "";

            string altText = await _ai.DescribeImageAsync(imageBytes, imgData.Name, hint);

            foreach (Image img in tx.Images)
            {
                if (img.Name == imgData.Name)
                {
                    img.DescriptiveText = altText;
                    break;
                }
            }

            // ✅ console output
            Console.WriteLine($"[IMAGE] {imgData.Name ?? "(no name)"} -> {altText}");
        }

        // Describe hypertext links
        foreach (HypertextLink link in tx.HypertextLinks)
        {
            string composite = $"Name: {link.Name}; Text: {link.Text}; Target: {link.Target}";
            link.DescriptiveText = await _ai.DescribeFieldAsync(composite);

            // ✅ console output
            Console.WriteLine($"[LINK]  {composite} -> {link.DescriptiveText}");
        }

        // Describe tables
        foreach (Table table in tx.Tables)
        {
            table.Select();
            tx.Selection.Save(out string tableHtml, StringStreamType.HTMLFormat);

            table.DescriptiveText = await _ai.DescribeHtmlTableAsync(tableHtml);

            // ✅ console output
            Console.WriteLine($"[TABLE] -> {table.DescriptiveText}");
        }

        // Save as PDF/A (or PDF/UA if your pipeline ensures tagging elsewhere)
        tx.Save(outputPdfAPath, StreamType.AdobePDFA);
    }
}
