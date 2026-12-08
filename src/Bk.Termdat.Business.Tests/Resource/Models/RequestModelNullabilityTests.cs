using System;
using System.Reflection;
using Bk.Termdat.Business.Resource.Models;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Resource.Models;

/// <summary>
/// ASP.NET Core treats every non-nullable reference member of a request model as required and answers 400 when it is missing.
/// The frontend leaves these members out when they are empty, so they must stay nullable (regression since 3.7.1).
/// </summary>
[TestFixture]
internal class RequestModelNullabilityTests
{
    private readonly NullabilityInfoContext nullabilityContext = new();

    [TestCase(typeof(PictureDetail), nameof(PictureDetail.EntityTag))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.DescriptionDe))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.DescriptionFr))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.DescriptionIt))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.DescriptionEn))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.DescriptionRm))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.SourceDe))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.SourceFr))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.SourceIt))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.SourceEn))]
    [TestCase(typeof(PictureDetail), nameof(PictureDetail.SourceRm))]
    [TestCase(typeof(SourceTemplateModification), nameof(SourceTemplateModification.TextDe))]
    [TestCase(typeof(SourceTemplateModification), nameof(SourceTemplateModification.TextFr))]
    [TestCase(typeof(SourceTemplateModification), nameof(SourceTemplateModification.TextIt))]
    [TestCase(typeof(SourceTemplateModification), nameof(SourceTemplateModification.TextEn))]
    [TestCase(typeof(SourceTemplateModification), nameof(SourceTemplateModification.TextRm))]
    [TestCase(typeof(AdminInfoCreate), nameof(AdminInfoCreate.Description))]
    [TestCase(typeof(AdminInfoUpdate), nameof(AdminInfoUpdate.Description))]
    [TestCase(typeof(EntryCommentUpdate), nameof(EntryCommentUpdate.Comment))]
    [TestCase(typeof(EntrySearchAndReplaceUpdate), nameof(EntrySearchAndReplaceUpdate.ReplaceValue))]
    [TestCase(typeof(EntryTemplateUpdate), nameof(EntryTemplateUpdate.Comment))]
    [TestCase(typeof(FileImportRequest), nameof(FileImportRequest.DomainIds))]
    [TestCase(typeof(FileImportRequest), nameof(FileImportRequest.GlossaryIds))]
    [TestCase(typeof(FileImportRequest), nameof(FileImportRequest.Comment))]
    public void RequestModel_OptionalMember_IsNullable(Type model, string member)
    {
        var property = model.GetProperty(member);

        Assert.That(nullabilityContext.Create(property).WriteState, Is.EqualTo(NullabilityState.Nullable));
    }
}
