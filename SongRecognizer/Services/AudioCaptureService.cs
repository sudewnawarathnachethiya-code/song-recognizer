using SongRecognizer.Models;
using NAudio.Wave;

namespace SongRecognizer.Services;

public class AudioCaptureService
{
    public event EventHandler<double>? LevelChanged;

    public async Task<byte[]> CaptureAsync(
        AudioSourceType sourceType,
        TimeSpan duration,
        CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        IWaveIn capture = sourceType == AudioSourceType.DesktopAudio
            ? new WasapiLoopbackCapture()
            : new WaveInEvent { WaveFormat = new WaveFormat(44100, 16, 1) };

        using (capture)
        using (var writer = new WaveFileWriter(new IgnoreDisposeStream(memoryStream), capture.WaveFormat))
        {
            var recordingStoppedTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            capture.DataAvailable += (_, args) =>
            {
                if (args.BytesRecorded <= 0) return;

                writer.Write(args.Buffer, 0, args.BytesRecorded);
                var peak = ComputePeak(args.Buffer, args.BytesRecorded, capture.WaveFormat);
                LevelChanged?.Invoke(this, peak);
            };

            capture.RecordingStopped += (_, args) =>
            {
                if (args.Exception is not null)
                {
                    recordingStoppedTcs.TrySetException(args.Exception);
                }
                else
                {
                    recordingStoppedTcs.TrySetResult(true);
                }
            };

            capture.StartRecording();

            try
            {
                await Task.Delay(duration, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                capture.StopRecording();
                await recordingStoppedTcs.Task;
                throw;
            }

            capture.StopRecording();
            await recordingStoppedTcs.Task;
            writer.Flush();
        }

        return memoryStream.ToArray();
    }

    private static double ComputePeak(byte[] buffer, int bytesRecorded, WaveFormat format)
    {
        double max = 0;

        if (format.Encoding == WaveFormatEncoding.IeeeFloat && format.BitsPerSample == 32)
        {
            for (int i = 0; i + 4 <= bytesRecorded; i += 4)
            {
                float sample = Math.Abs(BitConverter.ToSingle(buffer, i));
                if (sample > max) max = sample;
            }
        }
        else if (format.BitsPerSample == 16)
        {
            for (int i = 0; i + 2 <= bytesRecorded; i += 2)
            {
                double sample = Math.Abs(BitConverter.ToInt16(buffer, i) / 32768.0);
                if (sample > max) max = sample;
            }
        }

        return Math.Clamp(max, 0.0, 1.0);
    }

    private sealed class IgnoreDisposeStream : Stream
    {
        private readonly Stream _inner;
        public IgnoreDisposeStream(Stream inner) => _inner = inner;
        public override bool CanRead => _inner.CanRead;
        public override bool CanSeek => _inner.CanSeek;
        public override bool CanWrite => _inner.CanWrite;
        public override long Length => _inner.Length;
        public override long Position { get => _inner.Position; set => _inner.Position = value; }
        public override void Flush() => _inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
        public override void SetLength(long value) => _inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => _inner.Write(buffer, offset, count);
    }
}
