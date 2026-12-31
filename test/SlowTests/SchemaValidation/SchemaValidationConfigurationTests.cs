using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Raven.Client.Documents.Indexes;
using Raven.Client.Documents.Operations.Indexes;
using Raven.Client.Documents.Operations.SchemaValidation;
using Raven.Client.ServerWide;
using Raven.Server;
using Raven.Server.Config;
using Raven.Server.Documents.SchemaValidation;
using Raven.Server.ServerWide;
using Raven.Server.ServerWide.Context;
using Sparrow.Json;
using Sparrow.Json.Parsing;
using Tests.Infrastructure;
using Xunit;

namespace SlowTests.SchemaValidation;

public class SchemaValidationConfigurationTests : ReplicationTestBase
{
    public SchemaValidationConfigurationTests(ITestOutputHelper output) : base(output)
    {
    }
    
    [RavenFact(RavenTestCategory.JavaScript)]
    public async Task SchemaValidation_WhenExceedMaxDepth_ShouldThrow()
    {
        var settings = new Dictionary<string, string>
        {
            [RavenConfiguration.GetKey(x => x.SchemaValidation.MaxDepth)] = "2"
        };
        var server = GetNewServer(new ServerCreationOptions{CustomSettings = settings});
        
        var schemaDefinitionObj = new DynamicJsonValue
        {
            [SchemaValidatorConstants.Properties] = new DynamicJsonValue
            {
                ["Nested"] = new DynamicJsonValue
                {
                    [SchemaValidatorConstants.Properties] = new DynamicJsonValue
                    {
                        ["Nested"] = new DynamicJsonValue
                        {
                            [SchemaValidatorConstants.Properties] = new DynamicJsonValue
                            {
                                ["Prop"] = new DynamicJsonValue
                                {
                                    [SchemaValidatorConstants.Const] = "123"
                                }
                            }
                        }
                    }
                }
            }
        };

        using var context = JsonOperationContext.ShortTermSingleUse();
        using var schemaDefinition = context.ReadObject(schemaDefinitionObj, "test object");
        using var store = GetDocumentStore(new Options{Server = server});
        var configuration = new SchemaValidationConfiguration
        {
            Disabled = false,
            ValidatorsPerCollection = new Dictionary<string, SchemaDefinition>
            {
                { "TestObjs", new SchemaDefinition { Schema = schemaDefinition.ToString() } }
            }
        };
        await store.Maintenance.SendAsync(new ConfigureSchemaValidationOperation(configuration));

        using (var session = store.OpenAsyncSession())
        {
            await session.StoreAsync(new TestObj { Nested = new TestObj { Nested = new TestObj { Prop = "123" }} });
            var e = await Assert.ThrowsAnyAsync<Exception>(async () => await session.SaveChangesAsync());
            Assert.Contains("Raven.Client.Exceptions.SchemaValidation.SchemaValidationException: Maximum validation path depth of 2 exceeded.", e.Message);
        }
    }

    [RavenFact(RavenTestCategory.JavaScript)]
    public async Task SchemaValidation_WhenExceedRegexTimeout_ShouldThrow()
    {
        const string propValue = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaa!";
        const string pattern = "^([a-z]+)+$";
        
        var settings = new Dictionary<string, string>
        {
            [RavenConfiguration.GetKey(x => x.SchemaValidation.RegexTimeout)] = "1"
        };
        var server = GetNewServer(new ServerCreationOptions{CustomSettings = settings});
        
        var schemaDefinitionObj = new DynamicJsonValue
        {
            [SchemaValidatorConstants.Properties] = new DynamicJsonValue
            {
                ["Prop"] = new DynamicJsonValue
                {
                    [SchemaValidatorConstants.Pattern] = pattern
                }
            }
        };

        using var context = JsonOperationContext.ShortTermSingleUse();
        using var schemaDefinition = context.ReadObject(schemaDefinitionObj, "test object");
        using var store = GetDocumentStore(new Options{Server = server});
        var configuration = new SchemaValidationConfiguration
        {
            Disabled = false,
            ValidatorsPerCollection = new Dictionary<string, SchemaDefinition>
            {
                { "TestObjs", new SchemaDefinition { Schema = schemaDefinition.ToString() } }
            }
        };
        await store.Maintenance.SendAsync(new ConfigureSchemaValidationOperation(configuration));

        using (var session = store.OpenAsyncSession())
        {
            await session.StoreAsync(new TestObj { Prop = propValue });
            var e = await Assert.ThrowsAnyAsync<Exception>(async () => await session.SaveChangesAsync());
            Assert.Contains("Raven.Client.Exceptions.SchemaValidation.SchemaValidationException: The pattern matching of the value 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaa!' at 'Prop' timed out for pattern '^([a-z]+)+$'.", e.Message);
        }
    }

    [RavenFact(RavenTestCategory.Cluster | RavenTestCategory.Configuration, LicenseRequired = true)]
    public async Task LastModifiedTimeOfSchemaDefinitionIsTheSameOnAllClusterNodes()
    {
        const string schema = "{\"properties\":{\"Prop\":{\"maxLength\":3}}}";

        (List<RavenServer> nodes, RavenServer leader) = await CreateRaftCluster(3);
        using var store = GetDocumentStore(new Options { Server = leader, ReplicationFactor = 3 });

        ConfigureSchemaValidationOperationResult configureResult = await store.Maintenance.SendAsync(new ConfigureSchemaValidationOperation(new SchemaValidationConfiguration
        {
            ValidatorsPerCollection = new Dictionary<string, SchemaDefinition>
            {
                { "TestObjs", new SchemaDefinition { Schema = schema } }
            }
        }));
        await Cluster.WaitForRaftIndexToBeAppliedOnClusterNodesAsync(configureResult.RaftCommandIndex.Value, nodes);

        string lastModifiedTime = ReadStoredLastModifiedTime(leader, store.Database, "TestObjs");
        Assert.All(nodes, node => Assert.Equal(lastModifiedTime, ReadStoredLastModifiedTime(node, store.Database, "TestObjs")));

        // every node applies this command on its own and writes the whole database record back
        PutIndexResult[] indexResults = await store.Maintenance.SendAsync(new PutIndexesOperation(new IndexDefinition
        {
            Name = "TestObjs/ByProp",
            Maps = { "from o in docs.TestObjs select new { o.Prop }" }
        }));
        await Cluster.WaitForRaftIndexToBeAppliedOnClusterNodesAsync(indexResults[0].RaftCommandIndex, nodes);

        Assert.All(nodes, node => Assert.Equal(lastModifiedTime, ReadStoredLastModifiedTime(node, store.Database, "TestObjs")));
    }

    // reads the raw json, so the assertion is on what the node stored and not on what the deserializer produced
    private static string ReadStoredLastModifiedTime(RavenServer server, string database, string collection)
    {
        using (server.ServerStore.Engine.ContextPool.AllocateOperationContext(out ClusterOperationContext context))
        using (context.OpenReadTransaction())
        using (RawDatabaseRecord record = server.ServerStore.Cluster.ReadRawDatabaseRecord(context, database))
        {
            Assert.True(record.Raw.TryGet(nameof(DatabaseRecord.SchemaValidation), out BlittableJsonReaderObject configuration));
            Assert.True(configuration.TryGet(nameof(SchemaValidationConfiguration.ValidatorsPerCollection), out BlittableJsonReaderObject validators));
            Assert.True(validators.TryGet(collection, out BlittableJsonReaderObject definition));
            Assert.True(definition.TryGet(nameof(SchemaDefinition.LastModifiedTime), out string lastModifiedTime));

            return lastModifiedTime;
        }
    }
}

public class TestObj
{
    public string Prop { get; set; }
    public TestObj Nested { get; set; }
    public string Prop2 { get; set; }
}
