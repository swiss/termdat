using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using NUnit.Framework;

namespace Bk.Termdat.CrossCutting.Tests;

[TestFixture]
internal class RequiredMemberJsonModifierTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(RequiredMemberJsonModifier.IgnoreRequiredMembers)
    };

    [Test]
    public void IgnoreRequiredMembers_NotRegistered_DeserializeThrowsForMissingRequiredMember()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Model>("""{"Count":1}"""));
    }

    [Test]
    public void IgnoreRequiredMembers_MissingReferenceMember_LeavesNull()
    {
        var model = JsonSerializer.Deserialize<Model>("""{"Count":1}""", Options);

        Assert.That(model, Is.Not.Null);
        Assert.That(model!.Name, Is.Null);
    }

    [Test]
    public void IgnoreRequiredMembers_MissingValueMember_KeepsRequiredAndThrows()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Model>("""{"Name":"x"}""", Options));
    }

    [Test]
    public void IgnoreRequiredMembers_PresentMembers_ReadsValues()
    {
        var json = JsonSerializer.Serialize(new Model { Name = "x", Count = 2 }, Options);

        var model = JsonSerializer.Deserialize<Model>(json, Options);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(model!.Name, Is.EqualTo("x"));
            Assert.That(model.Count, Is.EqualTo(2));
        }
    }

    private sealed class Model
    {
        public required string Name { get; set; }
        public required int Count { get; set; }
    }
}
