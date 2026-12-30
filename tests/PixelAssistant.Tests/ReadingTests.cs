using System.Diagnostics;
using System.Text.Json;
using PixelAssistant.Voice;
using PixelAssistant.Workers;

namespace PixelAssistant.Tests;

public sealed class ReadingTests
{
    [Theory]
    [InlineData("""{"type":"handoff_request","input_transcript":"list the files"}""", "list the files")]
    [InlineData("""{"type":"message"}""", null)]
    public void OnlyHandoffsAreJobs(string item, string? job) => Assert.Equal(job, CodexVoice.Job(Json(item)));

    [Fact]
    public void ClaudesCommandIsShownWhole()
    {
        var question = ClaudeWorker.Read(Json("""{"tool_name":"Bash","input":{"command":"rm -r a\nrm -r b","description":"Tidy up"}}"""));
        Assert.Equal(new Question("Run this command?", "rm -r a\nrm -r b"), question);
    }

    [Fact]
    public void EverythingAnotherToolGetsIsShown()
    {
        var question = ClaudeWorker.Read(Json("""{"tool_name":"Write","input":{"file_path":"/tmp/é.txt","content":"hi"}}"""));
        Assert.Equal("Write this file?", question.Title);
        Assert.Contains("/tmp/é.txt", question.Detail);
        Assert.Contains("hi", question.Detail);
    }

    [Fact]
    public void WhatCodexWantsIsShownOrRefused()
    {
        var changes = new Dictionary<string, string> { ["1"] = "/tmp/a.txt\n+hello" };
        Assert.Equal(new Question("Run this command?", "touch a\n\nIt needs to write"),
            CodexWorker.Read("item/commandExecution/requestApproval", Json("""{"command":"touch a","reason":"It needs to write"}"""), changes));
        Assert.Equal(new Question("Change these files?", "/tmp/a.txt\n+hello"), CodexWorker.Read("item/fileChange/requestApproval", Json("""{"itemId":"1"}"""), changes));
        Assert.Null(CodexWorker.Read("item/fileChange/requestApproval", Json("""{"itemId":"2"}"""), changes));
        Assert.Null(CodexWorker.Read("item/permissions/requestApproval", Json("{}"), changes));
    }

    [Theory]
    [InlineData("", "http://127.0.0.1:11434/v1")]
    [InlineData("other-pc:8080", "http://other-pc:8080/v1")]
    [InlineData("https://example.org/v1/", "https://example.org/v1")]
    public void AnAddressCanBeShort(string url, string full) => Assert.Equal(full, LocalWorker.Base(url));

    [Fact]
    public void TextIsReadSentenceBySentenceWithoutMarks() =>
        Assert.Equal(["Of course.", "See a link", "It is done!"], Mouth.Sentences("Of **course**. See https://example.org/a?b=1\n\n---\nIt is `done`!"));

    [Theory]
    [InlineData("")]
    [InlineData("~/it's here; $(touch no) \"x\"")]
    public void NothingInAFolderOrArgumentRunsOnTheOtherComputer(string folder)
    {
        var line = Command.OnHost(folder, "printf", "%s|", "a b", "it's", "$(touch no)", "`touch no`", "\n");
        // NOTE: The second shell stands for the one that SSH starts. The folder does not exist, so only its error may come out.
        using var shell = Process.Start(new ProcessStartInfo("sh", ["-c", line]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
        var (said, problem) = (shell.StandardOutput.ReadToEnd(), shell.StandardError.ReadToEnd());
        if (folder.Length == 0) Assert.Equal("a b|it's|$(touch no)|`touch no`|\n|", said);
        else Assert.Contains("it's here; $(touch no) \"x\"", problem);
    }

    [Fact]
    public void AWorkerThatEndsAtOnceIsReportedWithItsReason()
    {
        // NOTE: On the engine's own loop, because the order of things is what is tested.
        new Loop().Run(async () =>
        {
            for (var i = 0; i < 20; i++)
            {
                using var worker = new ClaudeWorker(_ => Command.Create("", "/", "sh", "-c", "echo 'No such computer' >&2"), "");
                var problem = await Assert.ThrowsAsync<IOException>(() => worker.AskAsync("Hello", (_, _) => Task.FromResult(false), default).WaitAsync(TimeSpan.FromSeconds(5)));
                Assert.Equal("Claude stopped. No such computer", problem.Message);
            }
        });
    }

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;
}
