using Microsoft.Extensions.Options;

namespace TXTextControl.Accessibility.OpenAI;

public class OpenAIClient
{
    private readonly OpenAIDescriber _helper;

    public OpenAIClient(IOptions<OpenAIOptions> options)
    {
        var o = options.Value ?? new OpenAIOptions();
        var helper = new OpenAIDescriber(apiKey: o.ApiKey!, baseUrl: o.BaseUrl, model: o.Model);

        _helper = helper;
    }

    public Task<string> DescribeImageAsync(byte[] bytes, string? name, string? hint) =>
        _helper.DescribeImageAsync(bytes, name, hint);

    public Task<string> DescribeFieldAsync(string composite) =>
        _helper.DescribeFieldAsync(composite);

    public Task<string> DescribeHtmlTableAsync(string html) =>
        _helper.DescribeHtmlTableAsync(html);
}
