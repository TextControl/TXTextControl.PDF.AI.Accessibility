namespace TXTextControl.Accessibility.OpenAI;

public class OpenAIOptions
{
    public string? ApiKey { get; set; }
    public string? BaseUrl { get; set; }   // optional (e.g., Azure / proxy)
    public string? Model { get; set; }    // e.g., "gpt-4.1-mini"
}
