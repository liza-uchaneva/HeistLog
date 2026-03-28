using HeistLog.Infrastructure.Data.Entities;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Game> Games { get; set; } = null!;
    public DbSet<GameParticipant> GameParticipants { get; set; } = null!;
    public DbSet<PlayerInvite> PlayerInvites { get; set; } = null!;
    public DbSet<ObserverLink> ObserverLinks { get; set; } = null!;
    public DbSet<Clock> Clocks { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Unique constraint: one participant row per (game, user)
        builder.Entity<GameParticipant>()
            .HasIndex(gp => new { gp.GameId, gp.UserId })
            .IsUnique();

        // Unique index on invite token (used for lookup by token)
        builder.Entity<PlayerInvite>()
            .HasIndex(pi => pi.Token)
            .IsUnique();

        // Bind navigation properties to explicit FK columns.
        // Without this, EF would create shadow FK columns (CreatedById, UsedById)
        // because the property names don't match the default convention ({Nav}Id).
        builder.Entity<PlayerInvite>()
            .HasOne(pi => pi.CreatedBy)
            .WithMany()
            .HasForeignKey(pi => pi.CreatedByUserId);

        builder.Entity<PlayerInvite>()
            .HasOne(pi => pi.UsedBy)
            .WithMany()
            .HasForeignKey(pi => pi.UsedByUserId);

        // Unique index on observer link token
        builder.Entity<ObserverLink>()
            .HasIndex(ol => ol.Token)
            .IsUnique();

        builder.Entity<Clock>(entity =>
        {
            entity.HasOne(c => c.Game)
                .WithMany(g => g.Clocks)
                .HasForeignKey(c => c.GameId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
