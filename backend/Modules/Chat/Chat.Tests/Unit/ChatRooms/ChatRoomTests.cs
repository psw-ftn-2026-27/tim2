using Chat.Domain.ChatMessages;
using Chat.Domain.ChatRooms;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Chat.Tests.Unit.ChatRooms;

public class ChatRoomTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Member = Guid.NewGuid();
    private static readonly Guid OtherMember = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();
    private static readonly ChatAccess Access = ChatAccess.Group([Member, OtherMember], Owner);

    [Fact]
    public void A_participant_writes_a_message_in_the_room()
    {
        var room = ClubRoom();

        var message = room.Write(Member, "  Vidimo se u subotu  ", Access, DateTime.UtcNow);

        message.RoomId.Should().Be(room.Id);
        message.SenderId.Should().Be(Member);
        message.Text.Should().Be("Vidimo se u subotu");
    }

    [Fact]
    public void The_owner_takes_part_without_being_listed_among_the_members()
    {
        var room = ClubRoom();

        var message = room.Write(Owner, "Dobro došli", Access, DateTime.UtcNow);

        message.SenderId.Should().Be(Owner);
    }

    [Fact]
    public void Someone_who_does_not_take_part_cannot_write()
    {
        var room = ClubRoom();

        var write = () => room.Write(Stranger, "Zdravo", Access, DateTime.UtcNow);

        write.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void A_muted_participant_cannot_write()
    {
        var room = ClubRoom();
        room.Mute(Owner, Member, Access);

        var write = () => room.Write(Member, "Zdravo", Access, DateTime.UtcNow);

        write.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ChatMessage.MaxTextLength + 1)]
    public void An_empty_or_too_long_message_is_rejected(int length)
    {
        var room = ClubRoom();

        var write = () => room.Write(Member, new string('a', length), Access, DateTime.UtcNow);

        write.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_participant_can_delete_their_own_message()
    {
        var room = ClubRoom();
        var message = room.Write(Member, "Zdravo", Access, DateTime.UtcNow);

        var delete = () => room.EnsureCanDelete(message, Member, Access);

        delete.Should().NotThrow();
    }

    [Fact]
    public void A_participant_cannot_delete_another_participants_message()
    {
        var room = ClubRoom();
        var message = room.Write(OtherMember, "Zdravo", Access, DateTime.UtcNow);

        var delete = () => room.EnsureCanDelete(message, Member, Access);

        delete.Should().Throw<DomainException>();
    }

    [Fact]
    public void The_privileged_user_can_delete_another_participants_message()
    {
        var room = ClubRoom();
        var message = room.Write(Member, "Zdravo", Access, DateTime.UtcNow);

        var delete = () => room.EnsureCanDelete(message, Owner, Access);

        delete.Should().NotThrow();
    }

    [Fact]
    public void A_message_of_another_room_cannot_be_deleted_here()
    {
        var message = new ChatRoom(ChatRoom.ClubKey(Guid.NewGuid())).Write(Member, "Zdravo", Access, DateTime.UtcNow);
        var room = ClubRoom();

        var delete = () => room.EnsureCanDelete(message, Owner, Access);

        delete.Should().Throw<NotFoundException>();
    }

    [Fact]
    public void Only_a_privileged_user_can_mute()
    {
        var room = ClubRoom();

        var mute = () => room.Mute(Member, OtherMember, Access);

        mute.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_privileged_user_cannot_be_muted()
    {
        var room = ClubRoom();

        var mute = () => room.Mute(Owner, Owner, Access);

        mute.Should().Throw<DomainException>();
    }

    [Fact]
    public void Nobody_is_privileged_in_a_chat_of_two_users()
    {
        var room = new ChatRoom(ChatRoom.DirectKey(Member, OtherMember));
        var access = ChatAccess.Pair(Member, OtherMember);

        var mute = () => room.Mute(Member, OtherMember, access);

        mute.Should().Throw<DomainException>();
    }

    [Fact]
    public void Two_users_have_the_same_chat_whoever_opens_it()
    {
        var key = ChatRoom.DirectKey(Member, OtherMember);

        var otherKey = ChatRoom.DirectKey(OtherMember, Member);

        otherKey.Should().Be(key);
    }

    [Fact]
    public void A_user_cannot_chat_with_themselves()
    {
        var key = () => ChatRoom.DirectKey(Member, Member);

        key.Should().Throw<DomainException>();
    }

    [Fact]
    public void The_key_of_a_direct_chat_tells_each_user_who_the_other_one_is()
    {
        var key = ChatRoom.DirectKey(Member, OtherMember);

        var other = ChatRoom.OtherDirectUser(key, Member);

        other.Should().Be(OtherMember);
    }

    [Fact]
    public void The_key_of_a_direct_chat_of_two_others_has_no_other_user()
    {
        var key = ChatRoom.DirectKey(Member, OtherMember);

        var other = ChatRoom.OtherDirectUser(key, Guid.NewGuid());

        other.Should().BeNull();
    }

    [Fact]
    public void The_key_of_a_club_chat_has_no_other_user()
    {
        var key = ChatRoom.ClubKey(Guid.NewGuid());

        var other = ChatRoom.OtherDirectUser(key, Member);

        other.Should().BeNull();
    }

    [Fact]
    public void Reading_a_chat_again_moves_the_time_up_to_which_it_is_read()
    {
        var room = ClubRoom();
        var access = ChatAccess.Group([Member], Owner);
        room.MarkRead(Member, access, new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        var later = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);

        room.MarkRead(Member, access, later);

        room.ReadAt(Member).Should().Be(later);
    }

    [Fact]
    public void Someone_who_does_not_take_part_cannot_mark_the_chat_as_read()
    {
        var room = ClubRoom();
        var access = ChatAccess.Group([Member], Owner);

        var markRead = () => room.MarkRead(Guid.NewGuid(), access, DateTime.UtcNow);

        markRead.Should().Throw<NotFoundException>();
    }

    private static ChatRoom ClubRoom()
    {
        return new ChatRoom(ChatRoom.ClubKey(Guid.NewGuid()));
    }
}
