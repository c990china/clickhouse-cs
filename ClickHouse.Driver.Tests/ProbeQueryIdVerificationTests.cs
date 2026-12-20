using System;
using System.Reflection;
using ClickHouse.Driver;
using NUnit.Framework;

namespace ClickHouse.Driver.Tests;

/// <summary>
/// No-server verification tests for issue #624: the schema probe query
/// (SELECT ... WHERE 1=0) must not inherit the caller's InsertOptions.QueryId.
/// </summary>
[TestFixture]
public class ProbeQueryIdVerificationTests
{
    [Test]
    public void SchemaResolver_LoadAsync_Exists()
    {
        var resolverType = typeof(ClickHouse.Driver.Utility.SchemaResolver);
        var loadMethod = resolverType.GetMethod("LoadAsync", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(loadMethod, Is.Not.Null, "SchemaResolver.LoadAsync must exist");
    }

    [Test]
    public void QueryOptions_WithQueryId_Null_SetsQueryIdToNull()
    {
        var options = new QueryOptions { QueryId = "caller-123" };
        var withMethod = typeof(QueryOptions).GetMethod("WithQueryId", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(withMethod, Is.Not.Null);

        var result = (QueryOptions)withMethod.Invoke(options, new object[] { null });
        Assert.That(result.QueryId, Is.Null, "WithQueryId(null) must clear QueryId");
    }

    [Test]
    public void QueryOptions_WithQueryId_Null_PreservesOtherSettings()
    {
        var options = new QueryOptions
        {
            QueryId = "caller-123",
            Database = "testdb",
            Roles = new[] { "admin" },
            CustomSettings = new System.Collections.Generic.Dictionary<string, object> { { "max_threads", 4 } },
        };
        var withMethod = typeof(QueryOptions).GetMethod("WithQueryId", BindingFlags.NonPublic | BindingFlags.Instance);
        var result = (QueryOptions)withMethod.Invoke(options, new object[] { null });

        Assert.Multiple(() =>
        {
            Assert.That(result.QueryId, Is.Null);
            Assert.That(result.Database, Is.EqualTo("testdb"));
            Assert.That(result.Roles, Is.EquivalentTo(new[] { "admin" }));
            Assert.That(result.CustomSettings["max_threads"], Is.EqualTo(4));
        });
    }

    [Test]
    public void InsertOptions_WithQueryId_PreservesSettings()
    {
        var options = new InsertOptions
        {
            QueryId = "caller-456",
            Database = "testdb",
            UseSchemaCache = true,
            BatchSize = 5000,
        };
        var withMethod = typeof(InsertOptions).GetMethod("WithQueryId", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.That(withMethod, Is.Not.Null);

        var result = (InsertOptions)withMethod.Invoke(options, new object[] { "new-id" });
        Assert.Multiple(() =>
        {
            Assert.That(result.QueryId, Is.EqualTo("new-id"));
            Assert.That(result.Database, Is.EqualTo("testdb"));
            Assert.That(result.UseSchemaCache, Is.True);
            Assert.That(result.BatchSize, Is.EqualTo(5000));
        });
    }
}
