using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Raven.Client.Documents.Operations.Backups;
using Raven.Server.Documents.PeriodicBackup.GoogleCloud;

namespace Raven.Server.Documents.PeriodicBackup.Restore;

/// <summary>
/// Downloads a single object from Google Cloud Storage as a stream.
/// </summary>
/// <remarks>
/// The Google Cloud SDK has no API that returns a stream: it downloads into a stream that is given to it,
/// so <see cref="RavenGoogleCloudClient.DownloadObject"/> runs the download in the background and pipes it to the returned stream.
/// That download needs its client for as long as the stream is read, while the callers may dispose this download source
/// before they finish reading (see RemoteGetAttachmentStrategyProcessor). So every stream gets its own client and owns it.
/// </remarks>
public sealed class DownloadFromGoogleCloud : IDownloadSource
{
    private readonly GoogleCloudSettings _settings;
    private readonly Config.Categories.BackupConfiguration _backupConfiguration;
    private readonly CancellationToken _token;

    public DownloadFromGoogleCloud(GoogleCloudSettings settings, Config.Categories.BackupConfiguration backupConfiguration, CancellationToken token)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _backupConfiguration = backupConfiguration;
        _token = token;
    }

    public async Task<Stream> GetStream(string path)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(_token);
        RavenGoogleCloudClient client = null;
        try
        {
            client = new RavenGoogleCloudClient(_settings, _backupConfiguration, progress: null, cts.Token);

            // fail here, before the caller starts writing a response, when the object is missing or can't be read
            // (like the S3 and Azure downloads do). otherwise the error shows up only on the first read
            Google.Apis.Storage.v1.Data.Object obj;
            try
            {
                obj = await client.GetObjectAsync(path);
            }
            catch (Google.GoogleApiException e) when (e.HttpStatusCode == HttpStatusCode.NotFound)
            {
                // the SDK message starts with "The service storage has thrown an exception. HttpStatusCode is NotFound."
                throw new FileNotFoundException($"No such object '{path}' in Google Cloud bucket '{_settings.BucketName}'.", path, e);
            }
            catch (Google.GoogleApiException e) when (e.HttpStatusCode == HttpStatusCode.Forbidden)
            {
                throw new InvalidOperationException($"The Google credentials don't allow reading '{path}' from Google Cloud bucket '{_settings.BucketName}'.", e);
            }

            var download = client.DownloadObject(path);
            return new OwningDownloadStream(download, (long?)obj.Size, path, client, cts);
        }
        catch
        {
            client?.Dispose();
            cts.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        // the clients are owned by the streams returned from GetStream
    }

    /// <summary>
    /// Read-only stream over a running download that owns what the download needs (its client and cancellation),
    /// and fails when the download ends before the object's full size.
    /// </summary>
    public sealed class OwningDownloadStream : Stream
    {
        private readonly Stream _inner;
        private readonly long? _expectedLength;
        private readonly string _path;
        private readonly IDisposable _owner;
        private readonly CancellationTokenSource _cts;
        private long _position;
        private bool _disposed;

        public OwningDownloadStream(Stream inner, long? expectedLength, string path, IDisposable owner, CancellationTokenSource cts)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _expectedLength = expectedLength;
            _path = path;
            _owner = owner;
            _cts = cts ?? throw new ArgumentNullException(nameof(cts));
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => _position;
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return OnRead(_inner.Read(buffer, offset, count), count);
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            return OnRead(await _inner.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false), count);
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            return OnRead(await _inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false), buffer.Length);
        }

        private int OnRead(int read, int requested)
        {
            _position += read;

            // the pipe ends the stream (returns 0) also when no data arrived within its read timeout,
            // so a download that stalled would otherwise look like a complete (but truncated) object
            if (read == 0 && requested > 0 && _expectedLength.HasValue && _position != _expectedLength.Value)
                throw new IOException($"The download of '{_path}' from Google Cloud ended after {_position:#,#0} bytes, but the object has {_expectedLength.Value:#,#0} bytes.");

            return read;
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing && _disposed == false)
            {
                _disposed = true;

                // stop the background download if the stream wasn't read to the end
                _cts.Cancel();
                _inner.Dispose();
                _owner?.Dispose();
                _cts.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
