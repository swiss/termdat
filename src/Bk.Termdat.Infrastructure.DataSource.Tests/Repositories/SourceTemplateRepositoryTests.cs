using System;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Infrastructure.DataSource.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Bk.Termdat.Infrastructure.DataSource.Tests.Repositories;

[TestFixture]
internal class SourceTemplateRepositoryTests
{
    private SourceTemplateRepository sourceTemplateRepository;
    private DataContext context;

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        context = DatabaseHelper.PrepareContext(Guid.NewGuid().ToString("N"));
        sourceTemplateRepository = new SourceTemplateRepository(context);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        context.Dispose();
    }

    [Test]
    public async Task GetAll_WhenCalled_ReturnsAllUserSourceTemplates()
    {
        var data = (await sourceTemplateRepository.GetAll(1)).ToList();

        Assert.That(data, Has.Count.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(data[0].Id, Is.EqualTo(1));
            Assert.That(data[0].TextDe, Is.EqualTo("Text De1"));
            Assert.That(data[1].Id, Is.EqualTo(2));
            Assert.That(data[1].TextDe, Is.EqualTo("Text De2"));
        }
    }

    [Test]
    public async Task Create_WhenCalled_ShouldAddSourceTemplate()
    {
        var newSourceTemplate = NewSourceTemplate("Create");
        try
        {
            await sourceTemplateRepository.Create(newSourceTemplate);

            await context.SaveChangesAsync();

            Assert.That(newSourceTemplate.Id, Is.Not.Default);
            var persistedSourceTemplate = await context.SourceTemplates
                .AsNoTracking()
                .SingleOrDefaultAsync(s => s.Id == newSourceTemplate.Id);
            Assert.That(persistedSourceTemplate, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(persistedSourceTemplate.TextDe, Is.EqualTo("Text De Create"));
                Assert.That(persistedSourceTemplate.TextFr, Is.EqualTo("Text Fr Create"));
                Assert.That(persistedSourceTemplate.TextIt, Is.EqualTo("Text It Create"));
                Assert.That(persistedSourceTemplate.TextEn, Is.EqualTo("Text En Create"));
                Assert.That(persistedSourceTemplate.TextRm, Is.EqualTo("Text Rm Create"));
                Assert.That(persistedSourceTemplate.UserId, Is.EqualTo(1));
            }
        }
        finally
        {
            await RemoveSourceTemplate(newSourceTemplate);
        }
    }

    [Test]
    public async Task Update_WhenCalled_ShouldUpdateSourceTemplate()
    {
        var existingSourceTemplate = NewSourceTemplate("Update");
        await context.SourceTemplates.AddAsync(existingSourceTemplate);
        await context.SaveChangesAsync();
        try
        {
            var updateSourceTemplate = NewSourceTemplate("Updated");
            updateSourceTemplate.Id = existingSourceTemplate.Id;

            sourceTemplateRepository.Update(existingSourceTemplate, updateSourceTemplate);

            await context.SaveChangesAsync();

            var persistedSourceTemplate = await context.SourceTemplates
                .AsNoTracking()
                .SingleOrDefaultAsync(s => s.Id == existingSourceTemplate.Id);
            Assert.That(persistedSourceTemplate, Is.Not.Null);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(persistedSourceTemplate.TextDe, Is.EqualTo("Text De Updated"));
                Assert.That(persistedSourceTemplate.TextFr, Is.EqualTo("Text Fr Updated"));
                Assert.That(persistedSourceTemplate.TextIt, Is.EqualTo("Text It Updated"));
                Assert.That(persistedSourceTemplate.TextEn, Is.EqualTo("Text En Updated"));
                Assert.That(persistedSourceTemplate.TextRm, Is.EqualTo("Text Rm Updated"));
            }
        }
        finally
        {
            await RemoveSourceTemplate(existingSourceTemplate);
        }
    }

    [Test]
    public async Task Delete_WhenCalled_ShouldRemoveSourceTemplate()
    {
        var existingSourceTemplate = NewSourceTemplate("Delete");
        await context.SourceTemplates.AddAsync(existingSourceTemplate);
        await context.SaveChangesAsync();
        try
        {
            sourceTemplateRepository.Delete(existingSourceTemplate);

            var sourceTemplateBeforeSave = await context.SourceTemplates.SingleOrDefaultAsync(s => s.Id == existingSourceTemplate.Id);
            Assert.That(sourceTemplateBeforeSave, Is.Not.Null);

            await context.SaveChangesAsync();

            var sourceTemplateAfterSave = await context.SourceTemplates.SingleOrDefaultAsync(s => s.Id == existingSourceTemplate.Id);
            Assert.That(sourceTemplateAfterSave, Is.Null);
        }
        finally
        {
            await RemoveSourceTemplate(existingSourceTemplate);
        }
    }

    private static SourceTemplate NewSourceTemplate(string textSuffix)
    {
        return new SourceTemplate
        {
            TextDe = $"Text De {textSuffix}",
            TextFr = $"Text Fr {textSuffix}",
            TextIt = $"Text It {textSuffix}",
            TextEn = $"Text En {textSuffix}",
            TextRm = $"Text Rm {textSuffix}",
            UserId = 1,
            Created = DateTime.UtcNow.AddDays(-10),
            CreatedBy = "test@test.ch",
            Modified = DateTime.UtcNow.AddDays(-5),
            ModifiedBy = "test@test.ch",
        };
    }

    private async Task RemoveSourceTemplate(SourceTemplate sourceTemplate)
    {
        if (context.Entry(sourceTemplate).State is EntityState.Detached)
        {
            return;
        }

        context.SourceTemplates.Remove(sourceTemplate);
        await context.SaveChangesAsync();
    }
}
