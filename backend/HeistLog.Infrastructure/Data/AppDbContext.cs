using HeistLog.Infrastructure.Data.Entities;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Game> Games { get; set; }
    public DbSet<GameParticipant> GameParticipants { get; set; }
    public DbSet<PlayerInvite> PlayerInvites { get; set; }
    public DbSet<ObserverLink> ObserverLinks { get; set; }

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

        // Unique index on observer link token
        builder.Entity<ObserverLink>()
            .HasIndex(ol => ol.Token)
            .IsUnique();
    }
}
