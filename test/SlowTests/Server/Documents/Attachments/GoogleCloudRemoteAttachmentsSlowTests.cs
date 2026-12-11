using System.Collections.Generic;
using System.Threading.Tasks;
using Tests.Infrastructure;
using Xunit;

namespace SlowTests.Server.Documents.Attachments
{
    public class GoogleCloudRemoteAttachmentsSlowTests : RemoteAttachmentsGoogleCloudBase
    {
        public GoogleCloudRemoteAttachmentsSlowTests(ITestOutputHelper output) : base(output)
        {
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudAndGet(int attachmentsCount, int size)
        {
            await CanUploadRemoteAttachmentToCloudAndGetInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentFromDifferentCollectionsToGoogleCloudAndGet(int attachmentsCount, int size)
        {
            var collections = new List<string> { "Orders", "Products" };
            Assert.True(attachmentsCount > 32, "this test meant to have more than 32 attachments so we will have more than one document");
            await CanUploadRemoteAttachmentToCloudAndGetInternal(attachmentsCount, size, collections: collections);
        }


        [GoogleCloudRetryTheory]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentFromDifferentCollectionsToGoogleCloudAndDelete(int attachmentsCount, int size)
        {
            Assert.True(attachmentsCount > 32, "this test meant to have more than 32 attachments so we will have more than one document");
            var collections = new List<string> { "Orders", "Products" };
            await CanUploadRemoteAttachmentToCloudAndDeleteInternal(attachmentsCount, size, collections);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudAndDelete(int attachmentsCount, int size)
        {
            await CanUploadRemoteAttachmentToCloudAndDeleteInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(16, 3, 4)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudAndDeleteInTheSameTime(int attachmentsCount, int size, int attachmentsPerDoc)
        {
            await CanUploadRemoteAttachmentToCloudAndDeleteInTheSameTimeInternal(attachmentsCount, size, attachmentsPerDoc);
        }

        [GoogleCloudRetryFact]
        public async Task ShouldAddRemoteAtToAttachmentMetadataUsingGoogleCloudConfiguration()
        {
            await ShouldAddRemoteAtToAttachmentMetadataInternal();
        }

        [GoogleCloudRetryFact]
        public async Task ShouldNotThrowUsingRegularAttachmentsApiOnRemoteAttachmentToGoogleCloud()
        {
            await ShouldNotThrowUsingRegularAttachmentsApiOnRemoteAttachmentInternal();
        }

        [GoogleCloudRetryTheory]
        [InlineData(3, 3, 1)]
        [InlineData(16, 3, 4)]
        public async Task CanUploadRemoteAttachmentsFromDifferentCollectionsToGoogleCloudAndGetInBulk(int attachmentsCount, int size, int attachmentsPerDoc)
        {
            var collections = new List<string> { "Orders", "Products" };
            await CanUploadRemoteAttachmentsToCloudAndGetInBulkInternal(attachmentsCount, size, attachmentsPerDoc, collections);
        }

        [GoogleCloudRetryTheory]
        [InlineData(3, 3, 1)]
        [InlineData(16, 3, 4)]
        public async Task CanUploadRemoteAttachmentsToGoogleCloudAndGetInBulk(int attachmentsCount, int size, int attachmentsPerDoc)
        {
            await CanUploadRemoteAttachmentsToCloudAndGetInBulkInternal(attachmentsCount, size, attachmentsPerDoc);
        }

        [GoogleCloudRetryTheory]
        [InlineData(3, 3, 1)]
        [InlineData(16, 3, 4)]
        public async Task CanUploadRemoteAttachmentsToGoogleCloudAndDeleteInBulk(int attachmentsCount, int size, int attachmentsPerDoc)
        {
            await CanUploadRemoteAttachmentsToCloudAndDeleteInBulkInternal(attachmentsCount, size, attachmentsPerDoc);
        }

        [GoogleCloudRetryFact]
        public async Task CanUploadRemoteAttachmentToGoogleCloudIfItAlreadyExists_ShouldNotOverwrite()
        {
            await CanUploadRemoteAttachmentToCloudIfItAlreadyExists_ShouldNotOverwriteInternal(overwriteWithDummy: false);
        }

        [GoogleCloudRetryFact]
        public async Task CanUploadRemoteAttachmentToGoogleCloudIfItAlreadyExists_ShouldOverwriteIfBroken()
        {
            await CanUploadRemoteAttachmentToCloudIfItAlreadyExists_ShouldNotOverwriteInternal(overwriteWithDummy: true);
        }

        [GoogleCloudRetryFact]
        public async Task UploadRemoteAttachmentToGoogleCloudThenManuallyDeleteAndGetShouldThrow()
        {
            await UploadRemoteAttachmentToCloudThenManuallyDeleteAndGetShouldThrowInternal();
        }

        [GoogleCloudRetryFact]
        public async Task CanDeleteRemoteAttachmentFromGoogleCloudWhenItsNotExistsInGoogleCloud()
        {
            await CanDeleteRemoteAttachmentFromCloudWhenItsNotExistsInCloudInternal();
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudInClusterAndGet(int attachmentsCount, int size)
        {
            await CanUploadRemoteAttachmentToCloudInClusterAndGetInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudInClusterAndGet2(int attachmentsCount, int size)
        {
            await CanUploadRemoteAttachmentToCloudInClusterAndGet2Internal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudInClusterAndDelete(int attachmentsCount, int size)
        {
            await CanUploadRemoteAttachmentToCloudInClusterAndDeleteInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanUploadRemoteAttachmentToGoogleCloudFromBackupAndGet(int attachmentsCount, int size)
        {
            await CanUploadRemoteAttachmentToCloudFromBackupAndGet(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanExternalReplicateRemoteAttachmentAndThenUploadToGoogleCloudAndGet(int attachmentsCount, int size)
        {
            await CanExternalReplicateRemoteAttachmentAndThenUploadToCloudAndGet(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        public async Task CanBackupRemoteAttachments(int attachmentsCount, int size)
        {
            await CanBackupRemoteAttachmentsInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanExportImportWithRemoteAttachment(int attachmentsCount, int size)
        {
            await CanExportImportWithRemoteAttachmentInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanIndexWithRemoteAttachment(int attachmentsCount, int size)
        {
            await CanIndexWithRemoteAttachmentInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanEtlWithRemoteAttachmentAndRemoteOnDestination(int attachmentsCount, int size)
        {
            await CanEtlWithRemoteAttachmentAndRemoteOnDestinationInternal(attachmentsCount, size);
        }

        [GoogleCloudRetryTheory]
        [InlineData(1, 3)]
        [InlineData(64, 3)]
        public async Task CanEtlRemoteAttachmentsToDestination(int attachmentsCount, int size)
        {
            await CanEtlRemoteAttachmentsToDestinationInternal(attachmentsCount, size);
        }
    }
}
