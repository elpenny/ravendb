import { remoteAttachmentsUtils } from "./remoteAttachmentsUtils";

type RemoteAttachmentsAzureSettings = Raven.Client.Documents.Attachments.RemoteAttachmentsAzureSettings;
type RemoteAttachmentsConfiguration = Raven.Client.Documents.Attachments.RemoteAttachmentsConfiguration;

const destinationIdentifier = "azure-dest";

const azureSettingsBase: RemoteAttachmentsAzureSettings = {
    AccountName: "account",
    AccountKey: null,
    SasToken: null,
    StorageContainer: "container",
    RemoteFolderName: "folder",
};

const sasToken = "sv=2024-01-01&sig=abc";

function createConfiguration(azureSettings: RemoteAttachmentsAzureSettings): RemoteAttachmentsConfiguration {
    return {
        Disabled: false,
        Destinations: {
            [destinationIdentifier]: {
                Disabled: false,
                AzureSettings: azureSettings,
                S3Settings: null,
                GoogleCloudSettings: null,
            },
        },
    };
}

describe("remoteAttachmentsUtils azure credentials", () => {
    it("selects account key authentication when DTO has an account key", () => {
        const form = remoteAttachmentsUtils.mapFromDto(
            createConfiguration({ ...azureSettingsBase, AccountKey: "key" })
        );

        expect(form.destinations[0].azure.authType).toBe("accountKey");
        expect(form.destinations[0].azure.accountKey).toBe("key");
    });

    it("selects SAS token authentication when DTO has a SAS token", () => {
        const form = remoteAttachmentsUtils.mapFromDto(
            createConfiguration({ ...azureSettingsBase, SasToken: sasToken })
        );

        expect(form.destinations[0].azure.authType).toBe("sasToken");
        expect(form.destinations[0].azure.sasToken).toBe(sasToken);
    });

    it("keeps SAS token when a destination round-trips through the form", () => {
        const dto = createConfiguration({ ...azureSettingsBase, SasToken: sasToken });

        const roundTripped = remoteAttachmentsUtils.mapToDto(remoteAttachmentsUtils.mapFromDto(dto));

        expect(roundTripped.Destinations[destinationIdentifier].AzureSettings.SasToken).toBe(sasToken);
        expect(roundTripped.Destinations[destinationIdentifier].AzureSettings.AccountKey).toBeNull();
    });

    it("sends only the selected credential to the server", () => {
        const form = remoteAttachmentsUtils.mapFromDto(
            createConfiguration({ ...azureSettingsBase, AccountKey: "key" })
        );
        form.destinations[0].azure.authType = "sasToken";
        form.destinations[0].azure.sasToken = sasToken;

        const azureSettings = remoteAttachmentsUtils.mapToDto(form).Destinations[destinationIdentifier].AzureSettings;

        expect(azureSettings.SasToken).toBe(sasToken);
        expect(azureSettings.AccountKey).toBeNull();
    });
});

describe("remoteAttachmentsUtils google cloud", () => {
    const googleCloudSettings: Raven.Client.Documents.Attachments.RemoteAttachmentsGoogleCloudSettings = {
        BucketName: "bucket",
        RemoteFolderName: "folder",
        GoogleCredentialsJson: '{ "type": "service_account" }',
    };

    const configuration: RemoteAttachmentsConfiguration = {
        Disabled: false,
        Destinations: {
            "google-cloud-dest": {
                Disabled: false,
                S3Settings: null,
                AzureSettings: null,
                GoogleCloudSettings: googleCloudSettings,
            },
        },
    };

    it("maps a Google Cloud destination to the form", () => {
        const destination = remoteAttachmentsUtils.mapFromDto(configuration).destinations[0];

        expect(destination.provider).toBe("googleCloud");
        expect(destination.googleCloud.bucketName).toBe("bucket");
        expect(destination.googleCloud.remoteFolderName).toBe("folder");
        expect(destination.googleCloud.googleCredentialsJson).toBe('{ "type": "service_account" }');
        expect(destination.s3).toBeNull();
        expect(destination.azure).toBeNull();
    });

    it("keeps the Google Cloud settings, and only them, when a destination round-trips through the form", () => {
        const roundTripped = remoteAttachmentsUtils.mapToDto(remoteAttachmentsUtils.mapFromDto(configuration));
        const destination = roundTripped.Destinations["google-cloud-dest"];

        expect(destination.GoogleCloudSettings).toEqual(googleCloudSettings);
        expect(destination.S3Settings).toBeUndefined();
        expect(destination.AzureSettings).toBeUndefined();
    });
});
