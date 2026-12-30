using System.Diagnostics;
using System.Text.Json;
using PixelAssistant.Voice;
using PixelAssistant.Workers;

namespace PixelAssistant;

/// <summary>Speaks with the add-on, one JSON message per line. `docs/development.md` lists the messages.</summary>
public sealed class Engine : IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Conversation conversation;
    private readonly Action<string> write;

    public Engine(string data, Action<string> write)
    {
        this.write = write;
        var models = new ModelStore(Path.Combine(data, "models"));
        var pronunciation = Path.Combine(data, "pronunciation.txt");
        conversation = new Conversation(settings => new LocalVoice(models, settings.Voice, pronunciation), MakeWorker);
        conversation.Changed += ShowState;
        conversation.Heard += speech => Tell("said", speech);
        conversation.Preparing += text => Tell("preparing", new { text });
        conversation.Failed += text => Tell("problem", new { text });
        conversation.Asked += asked => Tell("question", new { asked.Id, session = asked.Session.Name, asked.Question.Title, asked.Question.Detail });
        conversation.Settled += id => Tell("settled", new { id });
    }

    private static IWorker MakeWorker(Settings settings)
    {
        Func<string[], ProcessStartInfo> On(string program) => arguments => Command.Create(settings.Host, settings.Folder, program, arguments);
        return settings.Worker switch
        {
            "codex" => new CodexWorker(On("codex"), settings.Model),
            "local" => new LocalWorker(settings.Url, settings.Model),
            _ => new ClaudeWorker(On("claude"), settings.Model),
        };
    }

    /// <summary>Goes on until the add-on closes its end.</summary>
    public async Task RunAsync(Stream input)
    {
        ShowState();
        using var lines = new StreamReader(input);
        // NOTE: Reading the standard input blocks, and must not hold up the conversation.
        while (await Task.Run(lines.ReadLine) is { } line)
        {
            if (line.Length == 0) continue;
            using var message = JsonDocument.Parse(line);
            _ = ObeyAsync(message.RootElement.Clone());
        }
        await conversation.StopAsync();
    }

    private async Task ObeyAsync(JsonElement message)
    {
        try
        {
            await DoAsync(message);
        }
        catch (Exception e)
        {
            Tell("problem", new { text = e.Message });
        }
    }

    private Task DoAsync(JsonElement message)
    {
        switch (message.GetProperty("type").GetString())
        {
            case "settings":
                return conversation.UseAsync(message.GetProperty("value").Deserialize<Settings>(Json)!);
            case "listen":
                return message.GetProperty("value").GetBoolean() ? conversation.StartAsync() : conversation.StopAsync();
            case "ask":
                return conversation.WorkAsync(message.GetProperty("value").GetString()!);
            case "allow":
                conversation.Answer(message.GetProperty("value").GetInt32(), true);
                break;
            case "refuse":
                conversation.Answer(message.GetProperty("value").GetInt32(), false);
                break;
            case "hush":
                conversation.Hush();
                break;
            case "new":
                conversation.StartSession();
                break;
            case "choose":
                conversation.Choose(message.GetProperty("value").GetInt32());
                break;
            case "end":
                conversation.End(message.GetProperty("value").GetInt32());
                break;
        }
        return Task.CompletedTask;
    }

    private void ShowState() => Tell("state", new
    {
        mood = conversation.Mood.ToString().ToLowerInvariant(),
        isListening = conversation.IsOn,
        current = conversation.Current.Id,
        sessions = conversation.Sessions.Select(session => new { session.Id, session.Name, isBusy = session.Jobs > 0 }),
    });

    private void Tell(string type, object value) => write(JsonSerializer.Serialize(new { type, value }, Json));

    public void Dispose() => conversation.Dispose();
}
