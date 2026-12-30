using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PixelAssistant.Workers;

/// <summary>A model behind an OpenAI-compatible address, such as Ollama, llama.cpp or LM Studio. It can talk, but not touch files.</summary>
public sealed partial class LocalWorker(string url, string model) : IWorker
{
    public const string OllamaUrl = "http://127.0.0.1:11434";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(5) };

    private readonly SemaphoreSlim turn = new(1, 1);
    private readonly List<object> messages = [new { role = "system", content = Manner.Text + " You cannot use the computer, so say so when asked to." }];
    private string model = model;

    public async Task<string> AskAsync(string request, AskUser ask, CancellationToken cancel)
    {
        await turn.WaitAsync(cancel);
        try
        {
            var site = Base(url);
            if (model.Length == 0) model = await FirstModelAsync(site, cancel);
            object question = new { role = "user", content = request };
            // NOTE: As one piece of a known length, because small servers do not all take it in parts.
            using var body = new StringContent(JsonSerializer.Serialize(new { model, messages = messages.Append(question) }), Encoding.UTF8, "application/json");
            using var response = await Http.PostAsync($"{site}/chat/completions", body, cancel);
            if (!response.IsSuccessStatusCode) throw new IOException($"The local model answered with error {(int)response.StatusCode}");
            var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancel);
            var said = Thoughts().Replace(result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "", "").Trim();
            messages.AddRange([question, new { role = "assistant", content = said }]);
            return said;
        }
        catch (HttpRequestException e) when (e.StatusCode is null)
        {
            throw new IOException($"Nothing answers at {Base(url)}");
        }
        finally
        {
            turn.Release();
        }
    }

    public static string Base(string url)
    {
        var site = (url.Length == 0 ? OllamaUrl : url.Contains("://") ? url : $"http://{url}").TrimEnd('/');
        return site.EndsWith("/v1") ? site : $"{site}/v1";
    }

    private static async Task<string> FirstModelAsync(string site, CancellationToken cancel)
    {
        var models = (await Http.GetFromJsonAsync<JsonElement>($"{site}/models", cancel)).GetProperty("data");
        return models.ValueKind == JsonValueKind.Array && models.GetArrayLength() > 0
            ? models[0].GetProperty("id").GetString()!
            : throw new IOException("There is no local model yet");
    }

    [GeneratedRegex("<think>.*?</think>", RegexOptions.Singleline)]
    private static partial Regex Thoughts();

    public void Dispose() { }
}
