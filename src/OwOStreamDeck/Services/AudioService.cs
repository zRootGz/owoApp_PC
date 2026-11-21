using System.IO;
using System.Media;

namespace OwOStreamDeck.Services;

public class AudioService : IDisposable
{
    private static readonly Lazy<AudioService> _instance = new(() => new AudioService());
    public static AudioService Instance => _instance.Value;

    private readonly object _lock = new();
    private readonly MemoryStream _proceduralStream;
    private readonly SoundPlayer _proceduralPlayer;

    private SoundPlayer? _customPlayer;
    private string? _customPlayerPath;
    private DateTime _lastCustomModified = DateTime.MinValue;

    public AudioService()
    {
        byte[] wavBytes = GenerateProceduralPopWav(frequency: 620, durationMs: 90, volume: 0.22);
        _proceduralStream = new MemoryStream(wavBytes);
        _proceduralPlayer = new SoundPlayer(_proceduralStream);
        try
        {
            _proceduralPlayer.Load();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to pre-load procedural sound: {ex.Message}");
        }
    }

    public void PlayNotification()
    {
        lock (_lock)
        {
            try
            {
                string customPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "notify.wav");
                if (File.Exists(customPath))
                {
                    var lastWrite = File.GetLastWriteTimeUtc(customPath);
                    if (_customPlayer == null || _customPlayerPath != customPath || _lastCustomModified != lastWrite)
                    {
                        _customPlayer?.Dispose();
                        _customPlayer = new SoundPlayer(customPath);
                        _customPlayerPath = customPath;
                        _lastCustomModified = lastWrite;
                        _customPlayer.Load();
                    }

                    _customPlayer.Play();
                }
                else
                {
                    _proceduralStream.Position = 0;
                    _proceduralPlayer.Play();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error playing audio notification: {ex.Message}");
            }
        }
    }

    public static byte[] GenerateProceduralPopWav(int frequency = 620, int durationMs = 90, double volume = 0.22)
    {
        const int sampleRate = 44100;
        const short channels = 1;
        const short bitsPerSample = 16;
        int numSamples = (int)(sampleRate * (durationMs / 1000.0));
        int subChunk2Size = numSamples * channels * (bitsPerSample / 8);
        int chunkSize = 36 + subChunk2Size;

        using var ms = new MemoryStream(44 + subChunk2Size);
        using var writer = new BinaryWriter(ms);

        // RIFF header
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(chunkSize);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

        // "fmt " sub-chunk
        writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16); // SubChunk1Size for PCM
        writer.Write((short)1); // AudioFormat: 1 = PCM
        writer.Write(channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * (bitsPerSample / 8)); // ByteRate
        writer.Write((short)(channels * (bitsPerSample / 8))); // BlockAlign
        writer.Write(bitsPerSample);

        // "data" sub-chunk
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        writer.Write(subChunk2Size);

        // PCM Samples (Smooth bell-like pop with gentle fade-out)
        double attackSamples = sampleRate * 0.005; // 5ms soft attack
        for (int i = 0; i < numSamples; i++)
        {
            double t = (double)i / sampleRate;
            double progress = (double)i / numSamples;

            double attack = (i < attackSamples) ? (i / attackSamples) : 1.0;
            double decay = Math.Pow(1.0 - progress, 2.5);
            double envelope = attack * decay;

            double sample = Math.Sin(2.0 * Math.PI * frequency * t);
            short pcm = (short)(sample * envelope * volume * short.MaxValue);

            writer.Write(pcm);
        }

        writer.Flush();
        return ms.ToArray();
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _customPlayer?.Dispose();
            _proceduralPlayer.Dispose();
            _proceduralStream.Dispose();
        }
    }
}
