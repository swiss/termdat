using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Business.Repositories;
using Bk.Termdat.Business.Resource.Models;
using Bk.Termdat.Business.Services;
using Bk.Termdat.CrossCutting.Exceptions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;
using NUnit.Framework;

namespace Bk.Termdat.Business.Tests.Services;

[TestFixture]
internal class CollectionValidationServiceTests
{
    private CollectionValidationService service;
    private readonly IClassificationRepository classificationRepository = Substitute.For<IClassificationRepository>();
    private CollectionCreate collectionCreate;

    [SetUp]
    public void SetUp()
    {
        service = new CollectionValidationService(classificationRepository);

        collectionCreate = new CollectionCreate
        {
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null,
            ActiveApi = true,
            ClassificationId = 1,
            Code = "1234567890"
        };
    }

    [Test]
    public void ValidateClassification_WhenClassificationNotFound_ThrowsBusinessValidationException()
    {
        classificationRepository.GetById(1).ReturnsNull();
        Assert.That(() => service.ValidateClassification(collectionCreate), Throws.InstanceOf<BusinessValidationException>());
    }

    [Test]
    public async Task ValidateClassification_WithoutClassificationId_ReturnsNull()
    {
        var collectionCreateNull = new CollectionCreate
        {
            Code = null,
            DescriptionDe = null,
            DescriptionEn = null,
            DescriptionFr = null,
            DescriptionIt = null,
            DescriptionRm = null,
            ActiveApi = false,
            ClassificationId = null
        };
        var result = await service.ValidateClassification(collectionCreateNull);
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task ValidateClassification_WhenClassificationExists_ReturnsClassification()
    {
        var classification = new Classification
        {
            Code = null,
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1
        };

        classificationRepository.GetById(1).Returns(classification);

        var result = await service.ValidateClassification(collectionCreate);
        Assert.That(result, Is.EqualTo(classification));
    }
}
