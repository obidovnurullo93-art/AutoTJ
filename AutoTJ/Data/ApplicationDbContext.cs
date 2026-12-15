using AutoTJ.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AutoTJ.Data;

public class ApplicationDbContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Car> Cars => Set<Car>();

    public DbSet<CarImage> CarImages => Set<CarImage>();

    public DbSet<Favorite> Favorites => Set<Favorite>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    public DbSet<UploadedCarImage> UploadedCarImages => Set<UploadedCarImage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Car>()
            .HasOne(car => car.User)
            .WithMany()
            .HasForeignKey(car => car.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Car>()
            .Property(car => car.Price)
            .HasPrecision(18, 2);

        builder.Entity<Car>()
            .Property(car => car.EngineVolume)
            .HasPrecision(4, 2);

        builder.Entity<Car>()
            .Property(car => car.Status)
            .HasConversion<string>()
            .HasDefaultValue(ModerationStatus.Published);

        builder.Entity<Car>()
            .Property(car => car.ViewCount)
            .HasDefaultValue(0);

        builder.Entity<CarImage>()
            .HasOne(image => image.Car)
            .WithMany(car => car.Images)
            .HasForeignKey(image => image.CarId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CarImage>()
            .Property(image => image.IsMain)
            .HasDefaultValue(false);

        builder.Entity<Favorite>()
            .HasOne(favorite => favorite.Car)
            .WithMany()
            .HasForeignKey(favorite => favorite.CarId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Favorite>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(favorite => favorite.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Favorite>()
            .HasIndex(favorite => new { favorite.UserId, favorite.CarId })
            .IsUnique();

        builder.Entity<Message>()
            .HasOne(message => message.Car)
            .WithMany()
            .HasForeignKey(message => message.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(message => message.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(message => message.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
            .Property(message => message.Type)
            .HasConversion<string>()
            .HasDefaultValue(MessageType.Text);

        builder.Entity<Message>()
            .Property(message => message.Status)
            .HasConversion<string>()
            .HasDefaultValue(MessageStatus.Sent);

        builder.Entity<Message>()
            .HasIndex(message => new { message.CarId, message.SenderId, message.ReceiverId });

        builder.Entity<MessageAttachment>()
            .HasOne(attachment => attachment.Message)
            .WithMany(message => message.Attachments)
            .HasForeignKey(attachment => attachment.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ContactMessage>()
            .Property(message => message.Status)
            .HasConversion<string>()
            .HasDefaultValue(ContactMessageStatus.New);

        builder.Entity<UploadedCarImage>()
            .HasIndex(image => image.FileName)
            .IsUnique();

        builder.Entity<UploadedCarImage>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(image => image.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
