using System;
using Sparrow.Json.Parsing;

namespace Raven.Client.Documents.Attachments;

/// <summary>
/// Configuration settings for storing attachments in Google Cloud Storage as part of the remote attachments feature.
/// </summary>
/// <remarks>
/// <para>
/// This class configures the remote storage destination for attachments using Google Cloud Storage.
/// Remote attachments allow offloading large attachment files from the local RavenDB database to cloud storage,
/// helping to reduce database size and improve performance for scenarios with many or large attachments.
/// </para>
/// <para>
/// Authentication uses a service account key: the JSON key file of a service account that can read and write objects in the bucket,
/// set in <see cref="GoogleCredentialsJson"/>.
/// </para>
/// <para>
/// This class is typically used in conjunction with <see cref="RemoteAttachmentsDestinationConfiguration"/> to define
/// where and how attachments should be uploaded to Google Cloud Storage.
/// </para>
/// </remarks>
public sealed class RemoteAttachmentsGoogleCloudSettings : IRemoteAttachmentsSettings, IDynamicJson
{
    /// <summary>
    /// Gets or sets the name of the Google Cloud Storage bucket where attachments will be stored.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The bucket must already exist. This property is required for the configuration to be valid.
    /// </para>
    /// </remarks>
    /// <value>The name of the Google Cloud Storage bucket.</value>
    public string BucketName { get; set; }

    /// <summary>
    /// Gets or sets the optional folder path within the bucket for organizing attachments.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This property allows you to organize attachments into a specific folder structure within the bucket.
    /// For example, you might use different folder names for different databases, environments, or tenants.
    /// </para>
    /// <para>
    /// The folder path can include forward slashes to create a multi-level structure.
    /// If not specified, attachments will be stored in the root of the bucket.
    /// </para>
    /// </remarks>
    /// <value>The remote folder name or <c>null</c> to use the bucket root.</value>
    /// <example>"production/database1" or "attachments/2024"</example>
    public string RemoteFolderName { get; set; }

    /// <summary>
    /// Gets or sets the JSON key of the Google Cloud service account used for authentication.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the content of the service account key file (not a path to it). The service account needs permission
    /// to create objects in the bucket (to upload attachments) and to read them (to download attachments).
    /// </para>
    /// </remarks>
    /// <value>The service account key JSON.</value>
    public string GoogleCredentialsJson { get; set; }

    internal bool HasSettings()
    {
        // Minimal enabling condition: the bucket must be set.
        return string.IsNullOrWhiteSpace(BucketName) == false;
    }

    public DynamicJsonValue ToJson()
    {
        return new DynamicJsonValue
        {
            [nameof(BucketName)] = BucketName,
            [nameof(RemoteFolderName)] = RemoteFolderName,
            [nameof(GoogleCredentialsJson)] = GoogleCredentialsJson
        };
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(BucketName);
        hc.Add(RemoteFolderName);
        hc.Add(GoogleCredentialsJson);
        return hc.ToHashCode();
    }

    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj))
            return true;
        if (obj is not RemoteAttachmentsGoogleCloudSettings other)
            return false;

        return BucketName == other.BucketName &&
               RemoteFolderName == other.RemoteFolderName &&
               GoogleCredentialsJson == other.GoogleCredentialsJson;
    }
}
