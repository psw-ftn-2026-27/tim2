using Chat.Domain.ChatRooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chat.Infrastructure.Persistence.ChatRooms;

internal static class ChatRoomConfiguration
{
    public static void ConfigureChatRooms(this ModelBuilder modelBuilder)
    {
        ConfigureChatRoom(modelBuilder.Entity<ChatRoom>());
        ConfigureMutedUser(modelBuilder.Entity<MutedUser>());
        ConfigureReadMarker(modelBuilder.Entity<ReadMarker>());
    }

    private static void ConfigureChatRoom(EntityTypeBuilder<ChatRoom> builder)
    {
        builder.Property(room => room.Key).HasMaxLength(100);
        builder.HasIndex(room => room.Key).IsUnique();

        builder.HasMany(room => room.MutedUsers)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(room => room.MutedUsers).AutoInclude();

        builder.HasMany(room => room.ReadMarkers)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(room => room.ReadMarkers).AutoInclude();
    }

    private static void ConfigureMutedUser(EntityTypeBuilder<MutedUser> builder)
    {
        builder.ToTable("MutedUsers");
        builder.Property(muted => muted.Id).ValueGeneratedNever();
        builder.HasIndex("ChatRoomId", nameof(MutedUser.UserId)).IsUnique();
    }

    private static void ConfigureReadMarker(EntityTypeBuilder<ReadMarker> builder)
    {
        builder.ToTable("ReadMarkers");
        builder.Property(marker => marker.Id).ValueGeneratedNever();
        builder.HasIndex("ChatRoomId", nameof(ReadMarker.UserId)).IsUnique();
    }
}
