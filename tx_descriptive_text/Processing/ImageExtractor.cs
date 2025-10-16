using System.Text.RegularExpressions;

namespace TXTextControl.Accessibility.Processing;

public static class ImageExtractor
{
    public sealed class ImageData
    {
        public string Base64Content { get; init; } = "";
        public string Format { get; init; } = "";
        public string Extension { get; init; } = "";
        public string? Name { get; init; }
    }

    public static List<ImageData> GetImageBase64Strings(string html)
    {
        var imageDatas = new List<ImageData>();

        var tagRegex = new Regex("<img\\b[^>]*>", RegexOptions.IgnoreCase);
        var srcRegex = new Regex("src=[\"']data:image/(?<format>[^;]+);base64,(?<data>[^\"']+)[\"']",
                                  RegexOptions.IgnoreCase);
        var nameRegex = new Regex("\\bname=[\"'](?<name>[^\"']+)[\"']",
                                  RegexOptions.IgnoreCase);

        foreach (Match tagMatch in tagRegex.Matches(html))
        {
            var tag = tagMatch.Value;

            var srcMatch = srcRegex.Match(tag);
            if (!srcMatch.Success) continue;

            var format = srcMatch.Groups["format"].Value;
            var base64Content = srcMatch.Groups["data"].Value;
            var extension = GetFileExtension(format);

            string? name = null;
            var nameMatch = nameRegex.Match(tag);
            if (nameMatch.Success)
                name = nameMatch.Groups["name"].Value;

            imageDatas.Add(new ImageData
            {
                Base64Content = base64Content,
                Format = format,
                Extension = extension,
                Name = name
            });
        }

        return imageDatas;
    }

    private static string GetFileExtension(string format) =>
        format.ToLower() switch
        {
            "jpeg" => ".jpg",
            "jpg" => ".jpg",
            "png" => ".png",
            "gif" => ".gif",
            "bmp" => ".bmp",
            "webp" => ".webp",
            "svg+xml" => ".svg",
            "tiff" => ".tif",
            "x-icon" => ".ico",
            _ => $".{format}"
        };
}
