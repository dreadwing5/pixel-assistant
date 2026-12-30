using SherpaOnnx;

namespace PixelAssistant.Voice;

/// <summary>Turns sound into words on this computer: Silero hears when somebody speaks, and Parakeet writes it down.</summary>
internal sealed class Ear : IDisposable
{
    public const int SampleRate = 16000, BlockSamples = 512;
    private const int Threads = 4;
    private const float QuietSeconds = 0.6f, ShortestSpeechSeconds = 0.2f, LongestSpeechSeconds = 25, BufferSeconds = 60;
    private const int BlocksBeforeSpeech = 12, BlocksBetweenGuesses = 12;

    private readonly OfflineRecognizer recognizer;
    private readonly VoiceActivityDetector detector;
    private readonly List<float> current = [];
    private int blocks;

    public Ear(ModelStore models)
    {
        var listener = new OfflineRecognizerConfig();
        listener.ModelConfig.Transducer.Encoder = Path.Combine(models.Listener, "encoder.int8.onnx");
        listener.ModelConfig.Transducer.Decoder = Path.Combine(models.Listener, "decoder.int8.onnx");
        listener.ModelConfig.Transducer.Joiner = Path.Combine(models.Listener, "joiner.int8.onnx");
        listener.ModelConfig.Tokens = Path.Combine(models.Listener, "tokens.txt");
        listener.ModelConfig.ModelType = "nemo_transducer";
        listener.ModelConfig.NumThreads = Threads;
        recognizer = new OfflineRecognizer(listener);
        var speech = new VadModelConfig { SampleRate = SampleRate };
        speech.SileroVad.Model = models.Detector;
        speech.SileroVad.WindowSize = BlockSamples;
        speech.SileroVad.MinSilenceDuration = QuietSeconds;
        speech.SileroVad.MinSpeechDuration = ShortestSpeechSeconds;
        speech.SileroVad.MaxSpeechDuration = LongestSpeechSeconds;
        detector = new VoiceActivityDetector(speech, BufferSeconds);
    }

    /// <summary>The words so far, and whether the sentence is over.</summary>
    public event Action<string, bool>? Heard;

    public void Listen(float[] block)
    {
        detector.AcceptWaveform(block);
        current.AddRange(block);
        if (!detector.IsSpeechDetected())
        {
            blocks = 0;
            // NOTE: The detector notices speech a moment late, and the first word is in what came before.
            if (current.Count > BlocksBeforeSpeech * BlockSamples) current.RemoveRange(0, current.Count - BlocksBeforeSpeech * BlockSamples);
        }
        else if (++blocks % BlocksBetweenGuesses == 0) Heard?.Invoke(Write([.. current]), false);
        while (!detector.IsEmpty())
        {
            var words = Write(detector.Front().Samples);
            detector.Pop();
            current.Clear();
            Heard?.Invoke(words, true);
        }
    }

    /// <summary>Forgets what was being said.</summary>
    public void Reset()
    {
        detector.Reset();
        current.Clear();
        blocks = 0;
    }

    private string Write(float[] samples)
    {
        using var stream = recognizer.CreateStream();
        stream.AcceptWaveform(SampleRate, samples);
        recognizer.Decode(stream);
        return stream.Result.Text.Trim();
    }

    public void Dispose()
    {
        detector.Dispose();
        recognizer.Dispose();
    }
}
