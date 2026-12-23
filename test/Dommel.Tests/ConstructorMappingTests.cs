using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Linq;
using Dapper;
using Xunit;

namespace Dommel.Tests;

public class ConstructorMappingTests
{
    public ConstructorMappingTests()
    {
        _ = DommelMapper.QueryCache; // Reference anything from DommelMapper to make sure the static ctor runs
    }

    [Fact]
    public void MapsPositionalRecord()
    {
        var result = Parse<PositionalRecord>("Id", "Name");
        Assert.Equal(new PositionalRecord(1, "Foo"), result);
    }

    [Fact]
    public void MapsPositionalRecordWithColumnAttribute()
    {
        var result = Parse<ColumnRecord>("Id", "FullName");
        Assert.Equal(new ColumnRecord(1, "Foo"), result);
    }

    [Fact]
    public void MapsClassWithoutParameterlessConstructor()
    {
        var result = Parse<ConstructorOnly>("Id", "Name");
        Assert.Equal(1, result.Id);
        Assert.Equal("Foo", result.Name);
    }

    [Fact]
    public void MapsClassWithPrivateParameterlessConstructor()
    {
        var result = Parse<PrivateConstructor>("Id", "Name");
        Assert.Equal(1, result.Id);
        Assert.Equal("Foo", result.Name);
    }

    [Fact]
    public void UsesExplicitConstructor()
    {
        var result = Parse<WithExplicitConstructor>("Id", "Name");
        Assert.True(result.ExplicitConstructorUsed);
        Assert.Equal(1, result.Id);
        Assert.Equal("Foo", result.Name);
    }

    [Fact]
    public void PrefersPublicParameterlessConstructor()
    {
        var result = Parse<BothConstructors>("Id", "FullName");
        Assert.False(result.ParameterizedConstructorUsed);
        Assert.Equal(1, result.Id);
        Assert.Equal("Foo", result.Name);
    }

    private static T Parse<T>(string idColumn, string nameColumn)
    {
        using var table = new DataTable();
        table.Columns.Add(idColumn, typeof(int));
        table.Columns.Add(nameColumn, typeof(string));
        table.Rows.Add(1, "Foo");

        using var reader = table.CreateDataReader();
        return reader.Parse<T>().Single();
    }

    private record PositionalRecord(int Id, string Name);

    private record ColumnRecord(int Id, [property: Column("FullName")] string Name);

    private class ConstructorOnly
    {
        public ConstructorOnly(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; }

        public string Name { get; }
    }

    private class PrivateConstructor
    {
        private PrivateConstructor()
        {
        }

        public int Id { get; private set; }

        public string? Name { get; private set; }
    }

    private class WithExplicitConstructor
    {
        public WithExplicitConstructor()
        {
        }

        [ExplicitConstructor]
        public WithExplicitConstructor(int id, string name) => ExplicitConstructorUsed = true;

        public bool ExplicitConstructorUsed { get; }

        public int Id { get; set; }

        public string? Name { get; set; }
    }

    private class BothConstructors
    {
        public BothConstructors()
        {
        }

        public BothConstructors(int id, string name) => ParameterizedConstructorUsed = true;

        public bool ParameterizedConstructorUsed { get; }

        public int Id { get; set; }

        [Column("FullName")]
        public string? Name { get; set; }
    }
}