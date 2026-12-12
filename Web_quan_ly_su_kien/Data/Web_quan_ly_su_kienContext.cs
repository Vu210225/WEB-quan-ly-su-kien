using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Web_quan_ly_su_kien.Models;

public class Web_quan_ly_su_kienContext(DbContextOptions<Web_quan_ly_su_kienContext> options) : IdentityDbContext(options)
{
    public DbSet<EventType> EventType { get; set; } = default!;
    public DbSet<Event> Event { get; set; } = default!;
    public DbSet<FollowedEvent> FollowedEvent { get; set; } = default!;
    public DbSet<EventRequest> EventRequest { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<FollowedEvent>()
            .HasIndex(f => new { f.UserId, f.EventCode })
            .IsUnique();

        builder.Entity<FollowedEvent>()
            .HasOne(f => f.Event)
            .WithMany(e => e.FollowedEvents)
            .HasForeignKey(f => f.EventCode)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Event>()
            .HasOne(e => e.EventType)
            .WithMany(et => et.Events)
            .HasForeignKey(e => e.EventTypeCode)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EventRequest>()
            .HasOne(r => r.EventType)
            .WithMany()
            .HasForeignKey(r => r.ProposedEventTypeCode)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
