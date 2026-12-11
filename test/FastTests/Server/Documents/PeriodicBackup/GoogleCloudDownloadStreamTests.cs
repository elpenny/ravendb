using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Raven.Server.Documents.PeriodicBackup.Restore;
using Tests.Infrastructure;
using Xunit;

namespace FastTests.Server.Documents.PeriodicBackup
{
    public class GoogleCloudDownloadStreamTests(ITestOutputHelper output) : NoDisposalNeeded(output)
    {
        [RavenFact(RavenTestCategory.BackupExportImport | RavenTestCategory.Attachments)]
        public async Task ReadingACompleteDownloadReturnsAllBytes()
        {
            var data = CreateData(100_000);
            using var stream = CreateStream(data, expectedLength: data.Length, out _, out _);

            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);

            Assert.Equal(data, copy.ToArray());
        }

        [RavenFact(RavenTestCategory.BackupExportImport | RavenTestCategory.Attachments)]
        public async Task ReadingADownloadThatEndsEarlyThrows()
        {
            // the pipe behind a Google Cloud download ends the stream when no data arrives within its read timeout,
            // which must not look like a complete (truncated) object
            var data = CreateData(1_000);
            using var stream = CreateStream(data, expectedLength: 5_000, out _, out _);

            using var copy = new MemoryStream();
            var e = await Assert.ThrowsAsync<IOException>(() => stream.CopyToAsync(copy));

            Assert.Contains($"ended after {1_000:#,#0} bytes", e.Message);
            Assert.Contains($"{5_000:#,#0} bytes", e.Message);
        }

        [RavenFact(RavenTestCategory.BackupExportImport | RavenTestCategory.Attachments)]
        public void SyncReadOfADownloadThatEndsEarlyThrows()
        {
            var data = CreateData(10);
            using var stream = CreateStream(data, expectedLength: 20, out _, out _);

            var buffer = new byte[64];
            Assert.Equal(10, stream.Read(buffer, 0, buffer.Length));
            Assert.Throws<IOException>(() => stream.Read(buffer, 0, buffer.Length));
        }

        [RavenFact(RavenTestCategory.BackupExportImport | RavenTestCategory.Attachments)]
        public async Task UnknownLengthDoesNotThrowAtTheEnd()
        {
            var data = CreateData(1_000);
            using var stream = CreateStream(data, expectedLength: null, out _, out _);

            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);

            Assert.Equal(data.Length, copy.Length);
        }

        [RavenFact(RavenTestCategory.BackupExportImport | RavenTestCategory.Attachments)]
        public void DisposingCancelsTheDownloadAndDisposesTheOwner()
        {
            var data = CreateData(1_000);
            var stream = CreateStream(data, expectedLength: data.Length, out var owner, out var cts);
            var token = cts.Token;

            stream.Dispose();

            Assert.True(token.IsCancellationRequested);
            Assert.True(owner.Disposed);

            // a second dispose must not touch the already disposed owner or token source
            stream.Dispose();
            Assert.Equal(1, owner.DisposeCount);
        }

        private static DownloadFromGoogleCloud.OwningDownloadStream CreateStream(byte[] data, long? expectedLength, out Owner owner, out CancellationTokenSource cts)
        {
            owner = new Owner();
            cts = new CancellationTokenSource();
            return new DownloadFromGoogleCloud.OwningDownloadStream(new MemoryStream(data), expectedLength, "folder/object", owner, cts);
        }

        private static byte[] CreateData(int size)
        {
            var data = new byte[size];
            new Random(size).NextBytes(data);
            return data;
        }

        private sealed class Owner : IDisposable
        {
            public int DisposeCount;
            public bool Disposed => DisposeCount > 0;

            public void Dispose() => DisposeCount++;
        }
    }
}
