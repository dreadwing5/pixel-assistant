using System.Diagnostics;
using System.Security.Cryptography;

namespace PixelAssistant.Voice;

/// <summary>Fetches the models for listening and speaking once, and keeps them.</summary>
public sealed class ModelStore(string folder)
{
    private const string Site = "https://github.com/k2-fsa/sherpa-onnx/releases/download/";
    private const int BlockBytes = 1 << 20;

    /// <param name="Files">What is needed of it. Empty when it is one plain file.</param>
    private sealed record Download(string Name, string Path, string Hash, long Bytes, string[] Files);

    private static readonly Download[] Needed =
    [
        new("silero_vad.onnx", "asr-models/silero_vad.onnx", "9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6", 643_854, []),
        new("sherpa-onnx-nemo-parakeet_tdt_transducer_110m-en-36000-int8", "asr-models/sherpa-onnx-nemo-parakeet_tdt_transducer_110m-en-36000-int8.tar.bz2",
            "f628312e9fdf8686374cb01a69425c41732529d540860311f16f37cbc32cfe9b", 108_035_095, ["encoder.int8.onnx", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt"]),
        new("kokoro-multi-lang-v1_0", "tts-models/kokoro-multi-lang-v1_0.tar.bz2", "554078e536e7f426be00f3bda601307dbc26b3baa3607af962abe61fe167c25c", 349_894_751,
            ["model.onnx", "voices.bin", "tokens.txt", "lexicon-us-en.txt", "lexicon-gb-en.txt", "LICENSE"]),
    ];

    public string Detector => Path.Combine(folder, Needed[0].Name);
    public string Listener => Path.Combine(folder, Needed[1].Name);
    public string Speaker => Path.Combine(folder, Needed[2].Name);

    /// <param name="report">Told how far it is, from 0 to 100, while something is downloading.</param>
    public async Task FetchAsync(Action<int> report, CancellationToken cancel)
    {
        Directory.CreateDirectory(folder);
        var missing = Needed.Where(download => !Path.Exists(Path.Combine(folder, download.Name))).ToList();
        var (all, done) = (missing.Sum(download => download.Bytes), 0L);
        using var http = new HttpClient();
        foreach (var download in missing)
        {
            var part = Path.Combine(folder, "download.part");
            await SaveAsync(http, download, part, bytes => report((int)((done + bytes) * 100 / all)), cancel);
            done += download.Bytes;
            var target = Path.Combine(folder, download.Name);
            if (download.Files.Length == 0) File.Move(part, target);
            else await UnpackAsync(part, download, target, cancel);
        }
    }

    private static async Task SaveAsync(HttpClient http, Download download, string part, Action<long> report, CancellationToken cancel)
    {
        using var response = await http.GetAsync(Site + download.Path, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        await using var from = await response.Content.ReadAsStreamAsync(cancel);
        await using var to = File.Create(part);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var block = new byte[BlockBytes];
        for (int read; (read = await from.ReadAtLeastAsync(block, BlockBytes, false, cancel)) > 0;)
        {
            hash.AppendData(block, 0, read);
            await to.WriteAsync(block.AsMemory(0, read), cancel);
            report(to.Length);
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != download.Hash) throw new InvalidDataException("The voice did not download correctly. Try again");
    }

    private static async Task UnpackAsync(string archive, Download download, string target, CancellationToken cancel)
    {
        // NOTE: Moved into place when complete, so that half a model is never taken for a whole one.
        var unpacking = $"{target}.new";
        if (Directory.Exists(unpacking)) Directory.Delete(unpacking, true);
        Directory.CreateDirectory(unpacking);
        using var tar = Process.Start(new ProcessStartInfo("tar",
            ["xjf", archive, "-C", unpacking, "--no-anchored", .. download.Files.Select(file => $"{download.Name}/{file}")]))!;
        await tar.WaitForExitAsync(cancel);
        if (tar.ExitCode != 0) throw new InvalidDataException("The voice could not be unpacked");
        Directory.Move(Path.Combine(unpacking, download.Name), target);
        Directory.Delete(unpacking, true);
        File.Delete(archive);
    }
}
