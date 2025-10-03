using System;
using System.Text.Json;
using System.Threading.Tasks;
using RestSharp;

public class ClaudeClient
{
    private readonly RestClient _client;
    private readonly string _apiKey;

    public ClaudeClient(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("API key cannot be null or empty.", nameof(apiKey));

        _apiKey = apiKey;
        _client = new RestClient("https://api.anthropic.com/v1/messages");
    }

    public async Task<string> SendAsync(string prompt, string model = "claude-sonnet-4-20250514")
    {
        var request = new RestRequest();       // Fixed for RestSharp v112
        request.Method = Method.Post;

        request.AddHeader("x-api-key", _apiKey);
        request.AddHeader("Content-Type", "application/json");
        request.AddHeader("anthropic-version", "2023-06-01");

        var body = new
        {
            model = model,
            max_tokens = 500,
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        };

        request.AddJsonBody(body);

        var response = await _client.ExecuteAsync(request);

        if (!response.IsSuccessful || string.IsNullOrEmpty(response.Content))
            return $"Error: {response.StatusCode} - {response.Content}";

        try
        {
            using var doc = JsonDocument.Parse(response.Content);

            if (doc.RootElement.TryGetProperty("content", out var contentArray) && contentArray.GetArrayLength() > 0)
            {
                var firstMessage = contentArray[0];
                if (firstMessage.TryGetProperty("text", out var textProperty))
                    return textProperty.GetString() ?? "(No response text)";
            }

            return "(No response text found)";
        }
        catch (JsonException ex)
        {
            return $"Error parsing JSON response: {ex.Message}";
        }
    }
}
