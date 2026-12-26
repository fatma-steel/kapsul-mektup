using KapsulMektup.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace KapsulMektup.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Letter> Letters => Set<Letter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
            value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value,
            value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);

        modelBuilder.Entity<Letter>(entity =>
        {
            entity.ToTable("letters");
            entity.HasKey(letter => letter.Id);
            entity.Property(letter => letter.SenderName).HasMaxLength(Letter.SenderNameMaxLength).IsRequired();
            entity.Property(letter => letter.RecipientEmail).HasMaxLength(Letter.EmailMaxLength);
            entity.Property(letter => letter.Title).HasMaxLength(Letter.TitleMaxLength).IsRequired();
            entity.Property(letter => letter.Body).HasMaxLength(Letter.BodyMaxLength).IsRequired();
            entity.Property(letter => letter.CreatedAtUtc).HasConversion(utcConverter);
            entity.Property(letter => letter.UnlockAtUtc).HasConversion(utcConverter);
            entity.Property(letter => letter.NotifiedAtUtc).HasConversion(nullableUtcConverter);
            entity.HasIndex(letter => new { letter.NotifiedAtUtc, letter.UnlockAtUtc });
        });
    }
}
