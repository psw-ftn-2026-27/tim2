using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Games.Application.HiddenPoints;
using Games.Application.LocationChallengeManagement;
using Games.Application.LocationChallengeSolving;
using Games.Application.Locations;
using Games.Application.SocialChallengeSolving;
using Games.Application.TreasureHuntSolving;
using Games.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;
using Xunit.Abstractions;

namespace Games.Tests.Integration.Audit;

// Both tests pass while the problem exists.
public class GamesAuditTests : BaseIntegrationTest
{
    private readonly ITestOutputHelper _output;

    public GamesAuditTests(GamesApiFactory factory, ITestOutputHelper output) : base(factory) => _output = output;

    [Fact]
    public async Task Photo_of_an_undiscovered_point_gives_its_gps_location()
    {
        var admin = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(JpegWithGps(45.2680, 19.8335));
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "telefon.jpg");
        var upload = await admin.PostAsync("/api/images", form);
        upload.EnsureSuccessStatusCode();
        var url = JsonDocument.Parse(await upload.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString()!;
        // The start is on the seeded position of Explorer, the hidden point about 100 m north of it.
        var create = await admin.PostAsJsonAsync("/api/games/location-challenges", new CreateLocationChallengeDto(
            "Provera", 50, new LocationDto(45.2671, 19.8335), [new HiddenPointDto(url, new LocationDto(45.2680, 19.8335))]));
        create.EnsureSuccessStatusCode();
        var id = await create.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        (await admin.PostAsync($"/api/games/location-challenges/{id}/publish", null)).EnsureSuccessStatusCode();

        var player = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        (await player.PostAsync($"/api/games/location-challenges/{id}/activate", null)).EnsureSuccessStatusCode();
        var progress = await player.GetFromJsonAsync<LocationChallengeProgressDto>($"/api/games/location-challenges/{id}/progress", JsonOptions);
        var point = progress!.HiddenPoints!.Single();
        point.Location.Should().BeNull();

        // Without a login, because the photos are static files.
        var photo = await Factory.CreateClient().GetByteArrayAsync(point.ImageUrl);
        var (latitude, longitude) = ReadGps(photo);
        _output.WriteLine($"GPS from the photo: {latitude}, {longitude}");
        latitude.Should().BeApproximately(45.2680, 0.00001);
        longitude.Should().BeApproximately(19.8335, 0.00001);
    }

    [Fact]
    public async Task Explorer_reads_a_draft_social_challenge_and_a_draft_treasure_hunt()
    {
        var player = Factory.CreateClientFor(WellKnownUsers.Explorer, "explorer");
        var draft = SocialChallengeSeed.DraftMorningRun;
        var hunt = TreasureHuntSeed.DraftOldTownWithThreeLocationChallenges;

        var social = await player.GetAsync($"/api/games/challenges/{draft.Id}/progress");
        var treasure = await player.GetAsync($"/api/games/treasure-hunts/{hunt.Id}/progress");
        var leaderboard = await player.GetAsync($"/api/games/treasure-hunts/{hunt.Id}/leaderboard");

        _output.WriteLine(await social.Content.ReadAsStringAsync());
        _output.WriteLine(await treasure.Content.ReadAsStringAsync());
        social.StatusCode.Should().Be(HttpStatusCode.OK);
        var shown = await social.Content.ReadFromJsonAsync<SocialChallengeProgressDto>(JsonOptions);
        shown!.Name.Should().Be(draft.Name);
        shown.Location.Should().Be(new LocationDto(draft.Location!.Latitude, draft.Location.Longitude));
        treasure.StatusCode.Should().Be(HttpStatusCode.OK);
        (await treasure.Content.ReadFromJsonAsync<TreasureHuntProgressDto>(JsonOptions))!.Description.Should().Be(hunt.Description);
        leaderboard.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // SOI, one APP1 segment with EXIF whose only content is a GPS directory, then the frame header with the size.
    private static byte[] JpegWithGps(double latitude, double longitude)
    {
        var tiff = new byte[128];
        "MM\0*"u8.CopyTo(tiff);
        Int(tiff, 4, 8);
        Short(tiff, 8, 1);
        Entry(tiff, 10, 0x8825, 4, 1, 26);
        Short(tiff, 26, 4);
        Entry(tiff, 28, 1, 2, 2, 'N' << 24);
        Entry(tiff, 40, 2, 5, 3, 80);
        Entry(tiff, 52, 3, 2, 2, 'E' << 24);
        Entry(tiff, 64, 4, 5, 3, 104);
        Degrees(tiff, 80, latitude);
        Degrees(tiff, 104, longitude);
        byte[] exif = [.. "Exif\0\0"u8, .. tiff];
        var length = exif.Length + 2;
        return [0xFF, 0xD8, 0xFF, 0xE1, (byte)(length >> 8), (byte)length, .. exif,
            0xFF, 0xC0, 0x00, 0x11, 0x08, 0x02, 0x58, 0x03, 0x20, .. new byte[16]];
    }

    private static void Short(byte[] target, int offset, int value) => BinaryPrimitives.WriteInt16BigEndian(target.AsSpan(offset), (short)value);
    private static void Int(byte[] target, int offset, int value) => BinaryPrimitives.WriteInt32BigEndian(target.AsSpan(offset), value);

    private static void Entry(byte[] target, int offset, int tag, int type, int count, int value)
    {
        BinaryPrimitives.WriteUInt16BigEndian(target.AsSpan(offset), (ushort)tag);
        Short(target, offset + 2, type);
        Int(target, offset + 4, count);
        Int(target, offset + 8, value);
    }

    private static void Degrees(byte[] target, int offset, double value)
    {
        Int(target, offset, (int)Math.Round(value * 1_000_000));
        Int(target, offset + 4, 1_000_000);
        Int(target, offset + 12, 1);
        Int(target, offset + 20, 1);
    }

    private static (double, double) ReadGps(byte[] photo)
    {
        var tiff = photo.AsSpan().IndexOf("Exif\0\0"u8) + 6;
        tiff.Should().BeGreaterThan(6);
        double Read(int offset) => BinaryPrimitives.ReadInt32BigEndian(photo.AsSpan(tiff + offset)) / (double)BinaryPrimitives.ReadInt32BigEndian(photo.AsSpan(tiff + offset + 4));
        return (Read(80), Read(104));
    }
}
