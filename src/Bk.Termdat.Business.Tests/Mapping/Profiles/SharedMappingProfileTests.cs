using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using Bk.Termdat.Business.Mapping.Profiles;
using Bk.Termdat.Business.Mapping.Resolvers;
using Bk.Termdat.Business.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ClearExtensions;
using NUnit.Framework;
using DomainModels = Bk.Termdat.Business.Domain.Models;
using ResourceModels = Bk.Termdat.Business.Resource.Models;

namespace Bk.Termdat.Business.Tests.Mapping.Profiles;

[TestFixture]
internal class SharedMappingProfileTests
{
    private ServiceProvider serviceProvider;
    private IMapper mapper;

    private readonly ICultureService cultureService = Substitute.For<ICultureService>();

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => cultureService);
        services.AddTransient(typeof(TranslationResolver<,>));
        services.AddTransient(typeof(LanguageTranslationResolver<,>));
        services.AddTransient(typeof(NewsItemTextResolver<,>));
        services.AddTransient(typeof(NewsItemTitleResolver<,>));
        serviceProvider = services.BuildServiceProvider();

        using var loggerFactory = LoggerFactory.Create(_ => { });
        var config = new MapperConfiguration(c =>
        {
            c.ConstructServicesUsing(serviceProvider.GetRequiredService);
            c.AddProfile(new SharedMappingProfile());
        }, loggerFactory);
        mapper = config.CreateMapper();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        serviceProvider.Dispose();
    }

    [SetUp]
    public void Setup()
    {
        cultureService.ClearSubstitute();

        cultureService.GetTranslation(Arg.Any<IEnumerable<DomainModels.IEntityNameTranslation>>()).Returns(x =>
        {
            var translations = x.Arg<IEnumerable<DomainModels.IEntityNameTranslation>>();
            return translations.FirstOrDefault(t => t.Language.IsoCode == "current")?.Name;
        });

        cultureService.GetTranslation(Arg.Any<IEnumerable<DomainModels.NewsItemTranslation>>()).Returns(x =>
        {
            var translations = x.Arg<IEnumerable<DomainModels.NewsItemTranslation>>();
            return translations.FirstOrDefault(t => t.Language.IsoCode == "current");
        });

        cultureService.GetLanguageTranslation(Arg.Any<IEnumerable<DomainModels.LanguageTranslation>>()).Returns(x =>
        {
            var translations = x.Arg<IEnumerable<DomainModels.LanguageTranslation>>();
            return translations.FirstOrDefault(t => t.Language.IsoCode == "current")?.Name;
        });
    }

    [Test]
    public void ValidateMappingConfiguration()
    {
        var mapperConfig = mapper.ConfigurationProvider;
        mapperConfig.AssertConfigurationIsValid();
    }

    [Test]
    public void Map_GlossaryToGlossarySummary_ShouldUseCurrentLanguageTranslation()
    {
        cultureService.GetCurrentIsoCode().Returns("current");
        var glossary = new DomainModels.Glossary
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "g1",
            Translations = new List<DomainModels.GlossaryTranslation>
            {
                new()
                {
                    Name = "Default Translation",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "default"
                    }
                },
                new()
                {
                    Name = "Current Translation",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "current"
                    }
                }
            }
        };

        var glossarySummary = mapper.Map<ResourceModels.GlossarySummary>(glossary);


        using (Assert.EnterMultipleScope())
        {
            Assert.That(glossarySummary.Id, Is.EqualTo(glossary.Id));
            Assert.That(glossarySummary.Code, Is.EqualTo(glossary.Code));
            Assert.That(glossarySummary.Name, Is.EqualTo("Current Translation"));
        }
    }

    private static readonly TestCaseData[] translationLanguageIsNullCases =
    [
        MapCase("Collection", m => m.Map<ResourceModels.CollectionSummary>(new DomainModels.Collection
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "Value",
            IsObsolete = false,
            Translations = new List<DomainModels.CollectionTranslation> { new() { Name = "Translation", Language = null } }
        })),
        MapCase("Office", m => m.Map<ResourceModels.OfficeSummary>(new DomainModels.Office
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "Value",
            Translations = new List<DomainModels.OfficeTranslation> { new() { Name = "Translation", Language = null } }
        })),
        MapCase("LenochClassification", m => m.Map<ResourceModels.LenochClassificationSummary>(new DomainModels.LenochClassification
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "Value",
            Translations = new List<DomainModels.LenochClassificationTranslation> { new() { Name = "Translation", Language = null } }
        })),
        MapCase("Language", m => m.Map<ResourceModels.LanguageDetail>(new DomainModels.Language
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            IsoCode = "de",
            Translations = new List<DomainModels.LanguageTranslation> { new() { Name = "Translation", Language = null } }
        })),
        MapCase("NewsItem", m => m.Map<ResourceModels.NewsItemSummary>(new DomainModels.NewsItem
        {
            CreatedBy = null,
            ModifiedBy = null,
            Translations = new List<DomainModels.NewsItemTranslation> { new() { Title = "Title", Text = "Text", Language = null } }
        })),
    ];

    [TestCaseSource(nameof(translationLanguageIsNullCases))]
    public void Map_WhenTranslationLanguageIsNull_ShouldThrowMappingException(Func<IMapper, object> map)
    {
        Assert.That(
            () => map(mapper),
            Throws.TypeOf<AutoMapperMappingException>().With.Message.EqualTo("Cannot map translation without provided Language"));
    }

    private static readonly TestCaseData[] currentLanguageNameCases =
    [
        MapNameCase("Office", m => m.Map<ResourceModels.OfficeSummary>(new DomainModels.Office
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "Value",
            Translations = CreateDefaultAndCurrentTranslations<DomainModels.OfficeTranslation>()
        }).Name),
        MapNameCase("LenochClassification", m => m.Map<ResourceModels.LenochClassificationSummary>(new DomainModels.LenochClassification
        {
            CreatedBy = null,
            ModifiedBy = null,
            Id = 1,
            Code = "Value",
            Translations = CreateDefaultAndCurrentTranslations<DomainModels.LenochClassificationTranslation>()
        }).Name),
    ];

    [TestCaseSource(nameof(currentLanguageNameCases))]
    public void Map_ToSummary_ShouldUseCurrentLanguageTranslation(Func<IMapper, string> mapName)
    {
        var name = mapName(mapper);

        Assert.That(name, Is.EqualTo("Current Translation"));
    }

    [Test]
    public void Map_ConceptSystemToConceptSystemSummary_ShouldMapId()
    {
        var conceptSystem = new DomainModels.ConceptSystem
        {
            Title = null,
            Id = 13,
            Created = DateTime.UtcNow.AddDays(-10),
            CreatedBy = "pp@bit.admin.ch",
            Modified = DateTime.UtcNow.AddDays(-5),
            ModifiedBy = "ls@bit.admin.ch",
        };

        var result = mapper.Map<ResourceModels.ConceptSystemSummary>(conceptSystem);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Id, Is.EqualTo(conceptSystem.Id));
    }

    [Test]
    public void Map_SubjectToSubjectSummary_ShouldMapSubjectAndDomainsWithCurrentLanguage()
    {
        cultureService.GetCurrentIsoCode().Returns("current");

        var subject = new DomainModels.Subject
        {
            Id = 1,
            Translations = new List<DomainModels.SubjectTranslation>
            {
                new()
                {
                    Id = 1,
                    LanguageId = 1,
                    SubjectId = 1,
                    Name = "SUBJECT 1",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "current"
                    }
                },
                new()
                {
                    Id = 2,
                    LanguageId = 2,
                    SubjectId = 1,
                    Name = "SUBJECT 1 ALT",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "default"
                    }
                },
            },
            Created = DateTime.UtcNow.AddDays(-10),
            CreatedBy = "test@test.ch",
            Modified = DateTime.UtcNow.AddDays(-5),
            ModifiedBy = "test@test.ch",
            Domains = new List<DomainModels.Domain>
            {
                new()
                {
                    Id = 1,
                    SubjectId = 1,
                    Created = DateTime.UtcNow.AddDays(-10),
                    CreatedBy = "test@test.ch",
                    Modified = DateTime.UtcNow.AddDays(-5),
                    ModifiedBy = "test@test.ch",
                    Translations = new List<DomainModels.DomainTranslation>
                    {
                        new()
                        {
                            Id = 1,
                            LanguageId = 1,
                            DomainId = 1,
                            Name = "DOMAIN 1",
                            Language = new DomainModels.Language
                            {
                                CreatedBy = null,
                                ModifiedBy = null,
                                IsoCode = "current"
                            }
                        },
                        new()
                        {
                            Id = 2,
                            LanguageId = 2,
                            DomainId = 1,
                            Name = "DOMAIN 1 ALT",
                            Language = new DomainModels.Language
                            {
                                CreatedBy = null,
                                ModifiedBy = null,
                                IsoCode = "default"
                            }
                        },
                    }
                },
                new()
                {
                    Id = 2,
                    SubjectId = 1,
                    Created = DateTime.UtcNow.AddDays(-10),
                    CreatedBy = "test@test.ch",
                    Modified = DateTime.UtcNow.AddDays(-5),
                    ModifiedBy = "test@test.ch",
                    Translations = new List<DomainModels.DomainTranslation>
                    {
                        new()
                        {
                            Id = 3,
                            LanguageId = 1,
                            DomainId = 2,
                            Name = "DOMAIN 2",
                            Language = new DomainModels.Language
                            {
                                CreatedBy = null,
                                ModifiedBy = null,
                                IsoCode = "current"
                            }
                        },
                        new()
                        {
                            Id = 4,
                            LanguageId = 2,
                            DomainId = 2,
                            Name = "DOMAIN 2 ALT",
                            Language = new DomainModels.Language
                            {
                                CreatedBy = null,
                                ModifiedBy = null,
                                IsoCode = "default"
                            }
                        },
                    }
                },
            }
        };
        var result = mapper.Map<ResourceModels.SubjectSummary>(subject);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Domains, Is.Not.Empty);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(1));
            Assert.That(result.Name, Is.EqualTo("SUBJECT 1"));
            Assert.That(result.Domains[0].Id, Is.EqualTo(1));
            Assert.That(result.Domains[0].SubjectId, Is.EqualTo(1));
            Assert.That(result.Domains[0].Name, Is.EqualTo("DOMAIN 1"));
            Assert.That(result.Domains[1].Id, Is.EqualTo(2));
            Assert.That(result.Domains[1].SubjectId, Is.EqualTo(1));
            Assert.That(result.Domains[1].Name, Is.EqualTo("DOMAIN 2"));
        }
    }

    [Test]
    public void Map_LanguageToLanguageDetail_ShouldUseCurrentLanguageTranslation()
    {
        cultureService.GetCurrentIsoCode().Returns("current");

        var language = new DomainModels.Language
        {
            Id = 1,
            IsoCode = "Value",
            SortIndex = 33,
            Created = new DateTime(2022, 1, 1, 1, 1, 1),
            Modified = new DateTime(2022, 1, 1, 1, 1, 1),
            CreatedBy = "CreatedBy",
            ModifiedBy = "ModifiedBy",
            Translations = new List<DomainModels.LanguageTranslation>()
            {
                new()
                {
                    Name = "Default Translation",
                    IsoCode = "default",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "default"
                    }
                },
                new()
                {
                    Name = "Current Translation",
                    IsoCode = "current",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "current"
                    }
                }
            }
        };

        var result = mapper.Map<ResourceModels.LanguageDetail>(language);

        Assert.That(result, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(language.Id));
            Assert.That(result.IsoCode, Is.EqualTo(language.IsoCode));
            Assert.That(result.Created, Is.EqualTo(language.Created));
            Assert.That(result.Modified, Is.EqualTo(language.Modified));
            Assert.That(result.CreatedBy, Is.EqualTo(language.CreatedBy));
            Assert.That(result.ModifiedBy, Is.EqualTo(language.ModifiedBy));
            Assert.That(result.Name, Is.EqualTo(language.Translations.Last().Name));
        }
    }

    [Test]
    public void ShouldMapAdminInfoSummary()
    {
        var adminInfo = new DomainModels.AdminInfo
        {
            Id = 13,
            Code = "Test",
            Description = "Description",
            Created = DateTime.UtcNow.AddDays(-10),
            CreatedBy = "pp@bit.admin.ch",
            Modified = DateTime.UtcNow.AddDays(-5),
            ModifiedBy = "ls@bit.admin.ch",
        };

        var result = mapper.Map<ResourceModels.AdminInfoSummary>(adminInfo);

        Assert.That(result, Is.Not.Null);
        Assert.That(result.Id, Is.EqualTo(adminInfo.Id));
        Assert.That(result.Code, Is.EqualTo(adminInfo.Code));
        Assert.That(result.Description, Is.EqualTo(adminInfo.Description));
    }

    [Test]
    public void Map_NewsItemToNewsItemSummary_ShouldMap()
    {
        var newsItem = new DomainModels.NewsItem
        {
            Id = 1,
            CreatedBy = "creator",
            ModifiedBy = "modifier",
            Created = DateTime.Now,
            Modified = DateTime.Now,
            Translations = new List<DomainModels.NewsItemTranslation>
            {
                new()
                {
                    Title = "German title",
                    Text = "German text",
                    Language = new DomainModels.Language
                    {
                        CreatedBy = null,
                        ModifiedBy = null,
                        IsoCode = "current"
                    }
                }
            }
        };

        var result = mapper.Map<ResourceModels.NewsItemSummary>(newsItem);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(1));
            Assert.That(result.Title, Is.EqualTo("German title"));
            Assert.That(result.Text, Is.EqualTo("German text"));
            Assert.That(result.CreatedBy, Is.EqualTo("creator"));
        }
    }

    private static TestCaseData MapCase(string displayName, Func<IMapper, object> map) =>
        new TestCaseData(map).SetArgDisplayNames(displayName);

    private static TestCaseData MapNameCase(string displayName, Func<IMapper, string> mapName) =>
        new TestCaseData(mapName).SetArgDisplayNames(displayName);

    private static List<TTranslation> CreateDefaultAndCurrentTranslations<TTranslation>()
        where TTranslation : DomainModels.IEntityNameTranslation, new() =>
    [
        new TTranslation
        {
            Name = "Default Translation",
            Language = new DomainModels.Language
            {
                CreatedBy = null,
                ModifiedBy = null,
                IsoCode = "default"
            }
        },
        new TTranslation
        {
            Name = "Current Translation",
            Language = new DomainModels.Language
            {
                CreatedBy = null,
                ModifiedBy = null,
                IsoCode = "current"
            }
        }
    ];
}
