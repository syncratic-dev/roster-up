using VolleyballApp.Application.Common;
using VolleyballApp.Application.Profiles;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Tests.Profiles;

public sealed class PlayerProfileServiceTests
{
    [Fact]
    public async Task UpsertCurrentAsync_creates_profile_for_current_user()
    {
        var store = new FakePlayerProfileStore();
        var service = new PlayerProfileService(
            new TestCurrentUserService("user-1"),
            store);

        var profile = await service.UpsertCurrentAsync(
            new UpsertPlayerProfileRequest("  Bailey  ", "  Toronto  ", null),
            CancellationToken.None);

        Assert.Equal("user-1", profile.ApplicationUserId);
        Assert.Equal("Bailey", profile.DisplayName);
        Assert.Equal("Toronto", profile.Location);
        Assert.Single(store.Profiles);
    }

    [Fact]
    public async Task UpsertCurrentAsync_updates_existing_profile_for_current_user()
    {
        var store = new FakePlayerProfileStore();
        var service = new PlayerProfileService(
            new TestCurrentUserService("user-1"),
            store);

        var created = await service.UpsertCurrentAsync(
            new UpsertPlayerProfileRequest("Bailey", null, null),
            CancellationToken.None);
        var updated = await service.UpsertCurrentAsync(
            new UpsertPlayerProfileRequest("Morgan", "Ottawa", "Setter"),
            CancellationToken.None);

        Assert.Equal(created.Id, updated.Id);
        Assert.Equal("Morgan", updated.DisplayName);
        Assert.Equal("Ottawa", updated.Location);
        Assert.Equal("Setter", updated.Bio);
        Assert.Single(store.Profiles);
    }

    [Fact]
    public async Task GetByIdAsync_returns_current_users_profile()
    {
        var store = new FakePlayerProfileStore();
        var service = new PlayerProfileService(
            new TestCurrentUserService("user-1"),
            store);
        var created = await service.UpsertCurrentAsync(
            new UpsertPlayerProfileRequest("Bailey", null, null),
            CancellationToken.None);

        var profile = await service.GetByIdAsync(created.Id, CancellationToken.None);

        Assert.NotNull(profile);
        Assert.Equal(created.Id, profile.Id);
    }

    [Fact]
    public async Task GetByIdAsync_does_not_return_another_users_profile()
    {
        var store = new FakePlayerProfileStore();
        var userOne = PlayerProfile.Create(
            "user-1",
            "Bailey",
            null,
            null,
            DateTime.UtcNow);
        var userTwo = PlayerProfile.Create(
            "user-2",
            "Morgan",
            null,
            null,
            DateTime.UtcNow);
        store.Profiles.AddRange([userOne, userTwo]);
        var service = new PlayerProfileService(
            new TestCurrentUserService("user-1"),
            store);

        var profile = await service.GetByIdAsync(userTwo.Id, CancellationToken.None);

        Assert.Null(profile);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("A")]
    public async Task UpsertCurrentAsync_rejects_invalid_display_name(string displayName)
    {
        var store = new FakePlayerProfileStore();
        var service = new PlayerProfileService(
            new TestCurrentUserService("user-1"),
            store);

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            service.UpsertCurrentAsync(
                new UpsertPlayerProfileRequest(displayName, null, null),
                CancellationToken.None));
    }

    private sealed class TestCurrentUserService(string userId) : ICurrentUserService
    {
        public string UserId => userId;
    }

    private sealed class FakePlayerProfileStore : IPlayerProfileStore
    {
        public List<PlayerProfile> Profiles { get; } = [];

        public Task<PlayerProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(Profiles.SingleOrDefault(profile => profile.Id == id));
        }

        public Task<PlayerProfile?> GetByApplicationUserIdAsync(
            string applicationUserId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                Profiles.SingleOrDefault(
                    profile => profile.ApplicationUserId == applicationUserId));
        }

        public Task AddAsync(PlayerProfile profile, CancellationToken cancellationToken)
        {
            Profiles.Add(profile);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
