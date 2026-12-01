using System.IO;
using System.Net.Http;

namespace VoiceAssistent.Speech;

public sealed class ProgressDownloadClient : IDisposable
{
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromHours(1);

    private readonly ResponseLengthRecorder _lengthRecorder = new(new HttpClientHandler());

    public ProgressDownloadClient()
    {
        HttpClient = new HttpClient(_lengthRecorder) { Timeout = DownloadTimeout };
    }

    public HttpClient HttpClient { get; }

    public Task CopyAsync(Stream source, Stream target, IProgress<int> percentProgress, CancellationToken cancellationToken) =>
        ProgressStreamCopier.CopyAsync(source, target, _lengthRecorder.ContentLength, percentProgress, cancellationToken);

    public void Dispose() => HttpClient.Dispose();
}
