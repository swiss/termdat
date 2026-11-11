using System;
using System.Text.Json.Serialization.Metadata;

namespace Bk.Termdat.CrossCutting;

/// <summary>
/// Lets System.Text.Json treat C# required members of reference types as optional, so a missing member stays null.
/// Request validation then reports missing members per field, and stored JSON written before a member existed still loads.
/// Required value type members stay required, as a missing value would otherwise silently become its default.
/// </summary>
public static class RequiredMemberJsonModifier
{
    public static void IgnoreRequiredMembers(JsonTypeInfo typeInfo)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);

        foreach (var property in typeInfo.Properties)
        {
            if (!property.PropertyType.IsValueType)
            {
                property.IsRequired = false;
            }
        }
    }
}
