using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using HeistLog.Infrastructure.Data.Entities;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>, IDataProtectionKeyContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ASP.NET data-protection keys (sign-in cookies), so they survive redeploys.
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
    public DbSet<Game> Games { get; set; } = null!;
    public DbSet<GameParticipant> GameParticipants { get; set; } = null!;
    public DbSet<PlayerInvite> PlayerInvites { get; set; } = null!;
    public DbSet<Clock> Clocks { get; set; } = null!;
    public DbSet<GameEntity> GameEntities { get; set; } = null!;
    public DbSet<EntityNote> EntityNotes { get; set; } = null!;
    public DbSet<EntityClockLink> EntityClockLinks { get; set; } = null!;
    public DbSet<FactionMember> FactionMembers { get; set; } = null!;
    public DbSet<EntityLink> EntityLinks { get; set; } = null!;
    public DbSet<SheetTemplate> SheetTemplates { get; set; } = null!;
    public DbSet<SheetInstance> SheetInstances { get; set; } = null!;
    public DbSet<SheetValue> SheetValues { get; set; } = null!;
    public DbSet<SheetNote> SheetNotes { get; set; } = null!;
    public DbSet<GamePlaybook> GamePlaybooks { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<GameParticipant>()
            .HasIndex(gp => new { gp.GameId, gp.UserId })
            .IsUnique();

        builder.Entity<PlayerInvite>()
            .HasIndex(pi => pi.Token)
            .IsUnique();

        builder.Entity<PlayerInvite>()
            .HasOne(pi => pi.CreatedBy)
            .WithMany()
            .HasForeignKey(pi => pi.CreatedByUserId);

        builder.Entity<PlayerInvite>()
            .HasOne(pi => pi.UsedBy)
            .WithMany()
            .HasForeignKey(pi => pi.UsedByUserId);

        builder.Entity<Clock>(entity =>
        {
            entity.HasOne(c => c.Game)
                .WithMany(g => g.Clocks)
                .HasForeignKey(c => c.GameId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // TPH: one GameEntities table, EntityType discriminator column
        builder.Entity<GameEntity>()
            .HasDiscriminator<string>("EntityType")
            .HasValue<Person>("Person")
            .HasValue<Place>("Place")
            .HasValue<Faction>("Faction");

        builder.Entity<FactionMember>(entity =>
        {
            entity.HasKey(m => new { m.FactionId, m.PersonId });
            entity.HasOne(m => m.Faction).WithMany(f => f.Members)
                .HasForeignKey(m => m.FactionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(m => m.Person).WithMany(p => p.Memberships)
                .HasForeignKey(m => m.PersonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<EntityLink>(entity =>
        {
            entity.HasOne(l => l.From).WithMany(e => e.OutgoingLinks)
                .HasForeignKey(l => l.FromEntityId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(l => l.To).WithMany(e => e.IncomingLinks)
                .HasForeignKey(l => l.ToEntityId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(l => l.Label).HasMaxLength(100);
            entity.Property(l => l.Color).HasMaxLength(10);
            entity.HasIndex(l => l.GameId);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_EntityLinks_NotSelf", "\"FromEntityId\" <> \"ToEntityId\"");
                t.HasCheckConstraint("CK_EntityLinks_Color",
                    "\"Color\" IN ('red','amber','green','blue','purple','grey')");
            });
        });

        builder.Entity<Game>()
            .HasOne(g => g.FactionTemplate).WithMany()
            .HasForeignKey(g => g.FactionTemplateId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<GameEntity>(entity =>
        {
            entity.HasOne(e => e.Game)
                .WithMany(g => g.Entities)
                .HasForeignKey(e => e.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedBy)
                .WithMany()
                .HasForeignKey(e => e.CreatedById);

            entity.Property(e => e.Name).HasMaxLength(200);
        });

        builder.Entity<EntityNote>(entity =>
        {
            entity.HasOne(n => n.Entity)
                .WithMany(e => e.Notes)
                .HasForeignKey(n => n.EntityId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(n => n.Author)
                .WithMany()
                .HasForeignKey(n => n.AuthorId);

            entity.Property(n => n.Visibility)
                .HasConversion<string>();
        });

        builder.Entity<EntityClockLink>(entity =>
        {
            entity.HasKey(el => new { el.EntityId, el.ClockId });

            entity.HasOne(el => el.Entity)
                .WithMany(e => e.ClockLinks)
                .HasForeignKey(el => el.EntityId)
                .OnDelete(DeleteBehavior.Cascade);

            // DB-level cascade: deleting a clock removes its links (entity is unaffected)
            entity.HasOne(el => el.Clock)
                .WithMany()
                .HasForeignKey(el => el.ClockId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SheetInstance>(entity =>
        {
            entity.HasOne(i => i.Game)
                .WithMany()
                .HasForeignKey(i => i.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.Template)
                .WithMany()
                .HasForeignKey(i => i.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<GamePlaybook>(entity =>
        {
            entity.HasOne(p => p.Game)
                .WithMany()
                .HasForeignKey(p => p.GameId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(p => p.Template)
                .WithMany()
                .HasForeignKey(p => p.TemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => new { p.GameId, p.TemplateId }).IsUnique();
        });

        // One character per player per game. Filtered so crew sheets (OwnerId null,
        // OwnerType 'crew') are excluded.
        builder.Entity<SheetInstance>()
            .HasIndex(i => new { i.GameId, i.OwnerId }, "IX_SheetInstances_GameId_OwnerId")
            .IsUnique()
            .HasFilter("\"OwnerType\" = 'character'");

        // One sheet per faction.
        builder.Entity<SheetInstance>()
            .HasIndex(i => new { i.GameId, i.OwnerId }, "IX_SheetInstances_FactionOwner")
            .IsUnique()
            .HasFilter("\"OwnerType\" = 'faction'");

        builder.Entity<SheetValue>(entity =>
        {
            entity.HasOne(v => v.Instance)
                .WithMany(i => i.Values)
                .HasForeignKey(v => v.InstanceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(v => new { v.InstanceId, v.FieldPath }).IsUnique();
        });

        builder.Entity<SheetNote>(entity =>
        {
            entity.HasOne(n => n.Instance)
                .WithMany(i => i.Notes)
                .HasForeignKey(n => n.InstanceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(n => n.Author)
                .WithMany()
                .HasForeignKey(n => n.AuthorId);

            entity.Property(n => n.Visibility)
                .HasConversion<string>();
        });

        builder.Entity<SheetTemplate>()
            .HasIndex(t => t.OwnerId);
    }
}
