using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Raven.Client.Documents;
using Raven.Client.Documents.Attachments;
using Raven.Client.Documents.Operations.Attachments.Remote;
using Raven.Client.Documents.Operations.Backups;
using Raven.Client.Exceptions;
using Raven.Client.Extensions;
using Raven.Client.Util;
using Raven.Server.Documents.PeriodicBackup.GoogleCloud;
using SlowTests.Server.Documents.ETL.Olap;
using Xunit;
using Object = Google.Apis.Storage.v1.Data.Object;

namespace SlowTests.Server.Documents.Attachments;

public abstract class RemoteAttachmentsGoogleCloudBase : RemoteAttachmentsHolder<RemoteAttachmentsGoogleCloudSettings>
{
    protected RemoteAttachmentsGoogleCloudBase RemoteAttachments;

    protected RemoteAttachmentsGoogleCloudBase(ITestOutputHelper output) : base(output)
    {
        RemoteAttachments = this;
    }

    public override IAsyncDisposable CreateCloudSettings([CallerMemberName] string caller = null)
    {
        Settings = Etl.GetGoogleCloudSettings(nameof(RemoteAttachments), $"{caller}-{Guid.NewGuid()}").ToRemoteAttachmentsGoogleCloudSettings();
        Assert.NotNull(Settings);

        return new AsyncDisposableAction(async () =>
        {
            await DisposeAttachmentsAndDeleteObjects();
        });
    }

    public override async Task<string> PutRemoteAttachmentsConfiguration(IDocumentStore store, RemoteAttachmentsGoogleCloudSettings settings, List<string> collections = null, string database = null, string id = null)
    {
        if (string.IsNullOrEmpty(database))
            database = store.Database;

        id ??= "conf-identifier-google-cloud";
        var config = new RemoteAttachmentsConfiguration
        {
            Destinations = new Dictionary<string, RemoteAttachmentsDestinationConfiguration>
            {
                {
                    id, new RemoteAttachmentsDestinationConfiguration
                    {
                        GoogleCloudSettings = settings,
                        Disabled = false,
                    }
                }
            },
            CheckFrequencyInSec = 1000
        };

        ModifyRemoteAttachmentsConfig?.Invoke(config);
        await store.Maintenance.ForDatabase(database).SendAsync(new ConfigureRemoteAttachmentsOperation(config));

        return id;
    }

    protected override async Task<List<FileInfoDetails>> GetBlobsFromCloudAndAssertForCount(RemoteAttachmentsGoogleCloudSettings settings, int expected, int timeout = 120_000)
    {
        List<Object> cloudObjects = null;
        var count = await WaitForValueAsync(async () =>
        {
            using (var client = CreateClient(settings))
            {
                cloudObjects = await client.ListObjectsAsync(prefix: settings.RemoteFolderName);
                return cloudObjects.Count;
            }
        }, expected, timeout);
        Assert.Equal(expected, count);

        if (expected == 0)
            Assert.Empty(cloudObjects);
        else
            Assert.NotNull(cloudObjects);

        return cloudObjects.Select(x => new FileInfoDetails
        {
            FullPath = x.Name,
            LastModified = x.UpdatedDateTimeOffset?.DateTime ?? DateTime.MinValue
        }).ToList();
    }

    protected override async Task OverwriteBlobInCloudWithDummyStream(RemoteAttachmentsGoogleCloudSettings settings, FileInfoDetails file)
    {
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes("EGOR")))
        using (var client = CreateClient(settings))
        {
            await client.UploadObjectAsync(file.FullPath, stream, new Dictionary<string, string>
            {
                { "Description", "GetBackupDescription" }
            });
        }
    }

    public override async Task DeleteObjects(RemoteAttachmentsGoogleCloudSettings settings)
    {
        if (settings == null)
            return;

        try
        {
            using (var client = CreateClient(settings))
            {
                var all = await client.ListObjectsAsync(prefix: settings.RemoteFolderName);
                foreach (var obj in all)
                    await client.DeleteObjectAsync(obj.Name);
            }
        }
        catch (Exception)
        {
            // ignored
        }
    }

    public override RemoteAttachmentsGoogleCloudSettings GetCloudSetting(string remoteFolderName, string caller = null)
    {
        return Etl.GetGoogleCloudSettings(remoteFolderName, caller).ToRemoteAttachmentsGoogleCloudSettings();
    }

    protected override void AssertUploadRemoteAttachmentToCloudThenManuallyDeleteAndGetShouldThrowInternal(RavenException e)
    {
        Assert.Contains("No such object", e.Message);
    }

    private static RavenGoogleCloudClient CreateClient(RemoteAttachmentsGoogleCloudSettings settings)
    {
        return new RavenGoogleCloudClient(settings.ToGoogleCloudSettings(), EtlTestBase.DefaultBackupConfiguration,
            cancellationToken: new CancellationTokenSource(TimeSpan.FromMinutes(5)).Token);
    }
}
