using FluentAssertions;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using HeistLog.Infrastructure.Schema;
using HeistLog.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class PlaybookServiceTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"pb_{Guid.NewGuid()}").Options);

    private static async Task<(Guid gameId, string gm, string player)> SeedGameAsync(AppDbContext db)
    {
        var gameId = Guid.NewGuid();
        db.Games.Add(new Game { Id = gameId, Name = "G", CreatedAt = DateTimeOffset.UtcNow });
        db.GameParticipants.Add(new GameParticipant { Id = Guid.NewGuid(), GameId = gameId, UserId = "gm", Role = GameRole.GM });
        db.GameParticipants.Add(new GameParticipant { Id = Guid.NewGuid(), GameId = gameId, UserId = "player", Role = GameRole.Player });
        await db.SaveChangesAsync();
        return (gameId, "gm", "player");
    }

    private static async Task<Guid> SeedTemplateAsync(AppDbContext db, string sheetType)
    {
        var id = Guid.NewGuid();
        db.SheetTemplates.Add(new SheetTemplate
        {
            Id = id, OwnerId = "gm", Name = $"{sheetType} tpl", Game = "HeistLog",
            SheetType = sheetType, SchemaJson = "{}", CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return id;
    }

    private static IPlaybookService NewService(AppDbContext db) => new PlaybookService(db);

    [Fact]
    public async Task Add_AsGm_CharacterTemplate_Succeeds()
    {
        using var db = NewDb();
        var (gameId, gm, _) = await SeedGameAsync(db);
        var templateId = await SeedTemplateAsync(db, "character");

        var dto = await NewService(db).AddAsync(gameId, gm, templateId);

        dto.TemplateId.Should().Be(templateId);
        dto.SortOrder.Should().Be(0);
        (await db.GamePlaybooks.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Add_AsPlayer_Throws()
    {
        using var db = NewDb();
        var (gameId, _, player) = await SeedGameAsync(db);
        var templateId = await SeedTemplateAsync(db, "character");

        var act = () => NewService(db).AddAsync(gameId, player, templateId);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Add_NonCharacterTemplate_Throws()
    {
        using var db = NewDb();
        var (gameId, gm, _) = await SeedGameAsync(db);
        var templateId = await SeedTemplateAsync(db, "crew");

        var act = () => NewService(db).AddAsync(gameId, gm, templateId);

        await act.Should().ThrowAsync<ArgumentException>().WithMessage("*character*");
    }

    [Fact]
    public async Task Add_Duplicate_Throws()
    {
        using var db = NewDb();
        var (gameId, gm, _) = await SeedGameAsync(db);
        var templateId = await SeedTemplateAsync(db, "character");
        await NewService(db).AddAsync(gameId, gm, templateId);

        var act = () => NewService(db).AddAsync(gameId, gm, templateId);

        await act.Should().ThrowAsync<ArgumentException>().WithMessage("*already*");
    }

    [Fact]
    public async Task List_AsParticipant_ReturnsOrdered()
    {
        using var db = NewDb();
        var (gameId, gm, player) = await SeedGameAsync(db);
        var t1 = await SeedTemplateAsync(db, "character");
        var t2 = await SeedTemplateAsync(db, "character");
        var svc = NewService(db);
        await svc.AddAsync(gameId, gm, t1);
        await svc.AddAsync(gameId, gm, t2);

        var list = await svc.ListAsync(gameId, player);

        list.Should().HaveCount(2);
        list[0].SortOrder.Should().Be(0);
        list[1].SortOrder.Should().Be(1);
    }

    [Fact]
    public async Task Remove_AsGm_DeletesRowNotTemplate()
    {
        using var db = NewDb();
        var (gameId, gm, _) = await SeedGameAsync(db);
        var templateId = await SeedTemplateAsync(db, "character");
        var dto = await NewService(db).AddAsync(gameId, gm, templateId);

        await NewService(db).RemoveAsync(gameId, gm, dto.Id);

        (await db.GamePlaybooks.CountAsync()).Should().Be(0);
        (await db.SheetTemplates.CountAsync()).Should().Be(1);
    }
}
