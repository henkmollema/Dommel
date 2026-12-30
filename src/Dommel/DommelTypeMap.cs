using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Dapper;

namespace Dommel;

/// <summary>
/// Dapper type map which supports <see cref="ColumnAttribute"/> and uses the
/// default type map to find constructors, for example those of positional records.
/// </summary>
internal sealed class DommelTypeMap : SqlMapper.ITypeMap
{
    private readonly Type _type;
    private readonly SqlMapper.ITypeMap _defaultTypeMap;
    private readonly CustomPropertyTypeMap _propertyTypeMap;

    public DommelTypeMap(Type type, SqlMapper.ITypeMap defaultTypeMap)
    {
        _type = type;
        _defaultTypeMap = defaultTypeMap;
        _propertyTypeMap = new CustomPropertyTypeMap(type,
            (_, columnName) => FindColumnProperty(columnName) ?? defaultTypeMap.GetMember(columnName)?.Property!);
    }

    public ConstructorInfo? FindConstructor(string[] names, Type[] types)
        => _defaultTypeMap.FindConstructor(Array.ConvertAll(names, GetMemberName), types);

    public ConstructorInfo? FindExplicitConstructor() => _defaultTypeMap.FindExplicitConstructor();

    public SqlMapper.IMemberMap? GetConstructorParameter(ConstructorInfo constructor, string columnName)
        => _defaultTypeMap.GetConstructorParameter(constructor, GetMemberName(columnName));

    public SqlMapper.IMemberMap? GetMember(string columnName) => _propertyTypeMap.GetMember(columnName);

    // Constructor parameters are matched by name, so translate [Column] names to property names
    private string GetMemberName(string columnName) => FindColumnProperty(columnName)?.Name ?? columnName;

    private PropertyInfo? FindColumnProperty(string columnName)
    {
        foreach (var property in _type.GetProperties())
        {
            if (property.GetCustomAttribute<ColumnAttribute>()?.Name == columnName)
            {
                return property;
            }
        }
        return null;
    }
}