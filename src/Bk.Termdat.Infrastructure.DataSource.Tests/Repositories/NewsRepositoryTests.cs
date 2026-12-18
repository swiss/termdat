using System;
using System.Linq;
using System.Threading.Tasks;
using Bk.Termdat.Business.Domain.Models;
using Bk.Termdat.Infrastructure.DataSource.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Bk.Termdat.Infrastructure.DataSource.Tests.Repositories;

[TestFixture]
internal sealed class NewsRepositoryTests
{
    private DataContext context;
    private NewsRepository repository;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<DataContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        context = new DataContext(options);
        context.Database.EnsureCreated();

        var de = new Language { Id = 1, IsoCode = "de", CreatedBy = "seed", ModifiedBy = "seed" };
        var fr = new Language { Id = 2, IsoCode = "fr", CreatedBy = "seed", ModifiedBy = "seed" };
        context.Languages.AddRange(de, fr);

        var now = DateTime.UtcNow;
        context.NewsItems.AddRange(
            new NewsItem
            {
                Id = 1,
                SortIndex = 2,
                IsEnabled = true,
                ValidFrom = now.AddDays(-2),
                ValidTo = now.AddDays(2),
                CreatedBy = "seed",
                ModifiedBy = "seed",
                Translations = [new NewsItemTranslation { LanguageId = 1, Title = "Active 2", Text = "Body 2" }],
            },
            new NewsItem
            {
                Id = 2,
                SortIndex = 1,
                IsEnabled = true,
                ValidFrom = now.AddDays(-1),
                ValidTo = now.AddDays(1),
                CreatedBy = "seed",
                ModifiedBy = "seed",
                Translations = [new NewsItemTranslation { LanguageId = 1, Title = "Active 1", Text = "Body 1" }],
            },
            new NewsItem
            {
                Id = 3,
                SortIndex = 3,
                IsEnabled = false,
                ValidFrom = now.AddDays(-1),
                ValidTo = now.AddDays(1),
                CreatedBy = "seed",
                ModifiedBy = "seed",
                Translations = [new NewsItemTranslation { LanguageId = 1, Title = "Disabled", Text = "Body 3" }],
            },
            new NewsItem
            {
                Id = 4,
                SortIndex = 4,
                IsEnabled = true,
                ValidFrom = now.AddDays(-10),
                ValidTo = now.AddDays(-5),
                CreatedBy = "seed",
                ModifiedBy = "seed",
                Translations = [new NewsItemTranslation { LanguageId = 1, Title = "Expired", Text = "Body 4" }],
            });
        context.SaveChanges();

        repository = new NewsRepository(context);
    }

    [TearDown]
    public void TearDown()
    {
        context.Dispose();
    }

    [Test]
    public async Task GetAllActive_WithMixedStatesAndDateRanges_ReturnsEnabledInDateRangeOrderedBySortIndex()
    {
        var active = (await repository.GetAllActive()).ToList();

        Assert.That(active.Select(x => x.Id), Is.EqualTo(new[] { 2, 1 }));
    }

    [Test]
    public async Task GetAll_WithSeededItems_ReturnsAllItemsOrderedBySortIndexWithTranslations()
    {
        var all = (await repository.GetAll()).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(all.Select(x => x.Id), Is.EqualTo(new[] { 2, 1, 3, 4 }));
            Assert.That(all.All(x => x.Translations.Count == 1), Is.True);
        }
    }

    [Test]
    public async Task GetNextBySortIndex_WithFollowingItem_ReturnsNextItem()
    {
        var next = await repository.GetNextBySortIndex(2);

        Assert.That(next?.Id, Is.EqualTo(3));
    }

    [Test]
    public async Task GetPreviousBySortIndex_WithPrecedingItem_ReturnsPreviousItem()
    {
        var previous = await repository.GetPreviousBySortIndex(2);

        Assert.That(previous?.Id, Is.EqualTo(2));
    }

    [Test]
    public async Task GetNextSortIndex_WithExistingItems_ReturnsMaxPlusOne()
    {
        var nextSortIndex = await repository.GetNextSortIndex();

        Assert.That(nextSortIndex, Is.EqualTo(5));
    }

    [Test]
    public async Task Update_WithExistingAndNewTranslations_UpdatesAndAddsTranslations()
    {
        var existing = await repository.GetById(1);
        var update = new NewsItem
        {
            Id = 1,
            SortIndex = existing.SortIndex,
            IsEnabled = false,
            ValidFrom = existing.ValidFrom,
            ValidTo = existing.ValidTo,
            CreatedBy = existing.CreatedBy,
            ModifiedBy = "editor",
            Translations =
            [
                new NewsItemTranslation { LanguageId = 1, Title = "Updated DE", Text = "Updated Body DE" },
                new NewsItemTranslation { LanguageId = 2, Title = "New FR", Text = "New Body FR" },
            ],
        };

        await repository.Update(existing, update);

        var reloaded = await repository.GetById(1);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(reloaded?.IsEnabled, Is.False);
            Assert.That(reloaded?.Translations.Single(t => t.LanguageId == 1).Title, Is.EqualTo("Updated DE"));
            Assert.That(reloaded?.Translations.Single(t => t.LanguageId == 2).Title, Is.EqualTo("New FR"));
        }
    }

    [Test]
    public async Task Create_WithNewItem_PersistsItem()
    {
        var created = new NewsItem
        {
            Id = 99,
            SortIndex = 5,
            IsEnabled = true,
            ValidFrom = DateTime.UtcNow.AddDays(-1),
            ValidTo = DateTime.UtcNow.AddDays(1),
            CreatedBy = "author",
            ModifiedBy = "author",
        };

        await repository.Create(created);
        await context.SaveChangesAsync();

        Assert.That(await repository.GetById(99), Is.Not.Null);
    }

    [Test]
    public async Task Delete_WithExistingItem_RemovesItem()
    {
        var existing = await repository.GetById(1);

        repository.Delete(existing);
        await context.SaveChangesAsync();

        Assert.That(await repository.GetById(1), Is.Null);
    }
}
