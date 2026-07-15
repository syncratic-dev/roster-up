using VolleyballApp.Application.Common;
using VolleyballApp.Application.Games;
using VolleyballApp.Domain.Games;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Tests.Games;

public sealed class GameServiceTests
{
    [Fact]
    public async Task CreateAsync_creates_public_open_game_and_adds_host_participant()
    {
        var host = CreateProfile("host-user", "Host");
        var store = new FakeGameStore([host]);
        var service = new GameService(new TestCurrentUserService("host-user"), store);

        var game = await service.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        Assert.Equal(host.Id, game.HostProfileId);
        Assert.Equal(GameStatus.Open, game.Status);
        Assert.Equal(GameVisibility.Public, game.Visibility);
        Assert.False(game.IsFull);
        Assert.True(game.CanJoin);
        Assert.True(game.IsHost);
        Assert.True(game.IsJoined);
        Assert.Equal(Game.JoinCodeLength, game.JoinCode.Length);
        Assert.Equal("Host", Assert.Single(game.Participants).DisplayName);
    }

    [Fact]
    public async Task ListAsync_returns_only_public_open_games()
    {
        var host = CreateProfile("host-user", "Host");
        var spectator = CreateProfile("spectator-user", "Spectator");
        var store = new FakeGameStore([host, spectator]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var spectatorService = new GameService(new TestCurrentUserService("spectator-user"), store);
        var open = await hostService.CreateAsync(CreateRequest(title: "Open Game"), CancellationToken.None);
        await hostService.CreateAsync(CreateRequest(title: "Unlisted Game", visibility: GameVisibility.Unlisted), CancellationToken.None);
        var locked = await hostService.CreateAsync(CreateRequest(title: "Locked Game"), CancellationToken.None);
        await hostService.LockAsync(locked.Id, CancellationToken.None);

        var games = await spectatorService.ListAsync(CancellationToken.None);

        var game = Assert.Single(games);
        Assert.Equal(open.Id, game.Id);
    }

    [Fact]
    public async Task ListAsync_excludes_games_current_user_has_joined()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var open = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);
        await playerService.JoinAsync(open.Id, CancellationToken.None);

        var games = await playerService.ListAsync(CancellationToken.None);

        Assert.Empty(games);
    }

    [Fact]
    public async Task JoinByCodeAsync_allows_unlisted_game()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(
            CreateRequest(maxPlayers: 4, visibility: GameVisibility.Unlisted),
            CancellationToken.None);

        var joined = await playerService.JoinByCodeAsync(
            new JoinGameRequest(created.JoinCode.ToLowerInvariant()),
            CancellationToken.None);

        Assert.True(joined.IsJoined);
        Assert.Equal(2, joined.Participants.Count);
    }

    [Fact]
    public async Task JoinAsync_allows_public_open_game_and_joined_list_excludes_hosted_games()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        var joined = await playerService.JoinAsync(created.Id, CancellationToken.None);
        var playerJoinedGames = await playerService.ListJoinedAsync(CancellationToken.None);
        var hostJoinedGames = await hostService.ListJoinedAsync(CancellationToken.None);

        Assert.True(joined.IsJoined);
        Assert.Equal(created.Id, Assert.Single(playerJoinedGames).Id);
        Assert.Empty(hostJoinedGames);
    }

    [Fact]
    public async Task ListHostedAsync_returns_current_users_hosted_games()
    {
        var host = CreateProfile("host-user", "Host");
        var otherHost = CreateProfile("other-user", "Other Host");
        var store = new FakeGameStore([host, otherHost]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var otherService = new GameService(new TestCurrentUserService("other-user"), store);
        var hosted = await hostService.CreateAsync(CreateRequest(title: "Hosted Game"), CancellationToken.None);
        await otherService.CreateAsync(CreateRequest(title: "Other Game"), CancellationToken.None);

        var games = await hostService.ListHostedAsync(CancellationToken.None);

        Assert.Equal(hosted.Id, Assert.Single(games).Id);
    }

    [Fact]
    public async Task JoinByCodeAsync_rejects_private_game_for_unrelated_user()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(
            CreateRequest(visibility: GameVisibility.Private),
            CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            playerService.JoinByCodeAsync(new JoinGameRequest(created.JoinCode), CancellationToken.None));
    }

    [Fact]
    public async Task JoinAsync_rejects_unlisted_game()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(
            CreateRequest(visibility: GameVisibility.Unlisted),
            CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            playerService.JoinAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_hides_private_game_from_unrelated_user()
    {
        var host = CreateProfile("host-user", "Host");
        var spectator = CreateProfile("spectator-user", "Spectator");
        var store = new FakeGameStore([host, spectator]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var spectatorService = new GameService(new TestCurrentUserService("spectator-user"), store);
        var created = await hostService.CreateAsync(
            CreateRequest(visibility: GameVisibility.Private),
            CancellationToken.None);

        var details = await spectatorService.GetByIdAsync(created.Id, CancellationToken.None);

        Assert.Null(details);
    }

    [Fact]
    public async Task LockAsync_and_UnlockAsync_are_host_only_lifecycle_actions()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(), CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            playerService.LockAsync(created.Id, CancellationToken.None));

        var locked = await hostService.LockAsync(created.Id, CancellationToken.None);
        Assert.Equal(GameStatus.Locked, locked.Status);
        Assert.False(locked.CanJoin);

        var unlocked = await hostService.UnlockAsync(created.Id, CancellationToken.None);
        Assert.Equal(GameStatus.Open, unlocked.Status);
        Assert.True(unlocked.CanJoin);
    }

    [Fact]
    public async Task StartAsync_moves_open_game_to_in_progress_and_blocks_join()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        var started = await hostService.StartAsync(created.Id, CancellationToken.None);

        Assert.Equal(GameStatus.InProgress, started.Status);
        Assert.NotNull(started.StartedAtUtc);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            playerService.JoinByCodeAsync(new JoinGameRequest(created.JoinCode), CancellationToken.None));
    }

    [Fact]
    public async Task CompleteAsync_requires_host_and_creates_score_records()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(), CancellationToken.None);
        await hostService.StartAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            playerService.CompleteAsync(created.Id, CompleteRequest(), CancellationToken.None));

        var completed = await hostService.CompleteAsync(created.Id, CompleteRequest(), CancellationToken.None);

        Assert.Equal(GameStatus.Completed, completed.Status);
        Assert.NotNull(completed.CompletedAtUtc);
        Assert.NotNull(completed.Result);
        var result = completed.Result;
        Assert.Equal(2, result.ScoreLines.Count);
        Assert.Contains(result.ScoreLines, line => line.DisplayLabel == "Team A" && line.Result == GameScoreLineResult.Win);
        Assert.Contains(result.ScoreLines, line => line.DisplayLabel == "Team B" && line.Result == GameScoreLineResult.Loss);
    }

    [Fact]
    public async Task CompleteAsync_blocks_second_completion()
    {
        var host = CreateProfile("host-user", "Host");
        var store = new FakeGameStore([host]);
        var service = new GameService(new TestCurrentUserService("host-user"), store);
        var created = await service.CreateAsync(CreateRequest(), CancellationToken.None);
        await service.StartAsync(created.Id, CancellationToken.None);
        await service.CompleteAsync(created.Id, CompleteRequest(), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CompleteAsync(created.Id, CompleteRequest(), CancellationToken.None));
    }

    [Fact]
    public async Task CompleteAsync_rejects_tied_scores()
    {
        var host = CreateProfile("host-user", "Host");
        var store = new FakeGameStore([host]);
        var service = new GameService(new TestCurrentUserService("host-user"), store);
        var created = await service.CreateAsync(CreateRequest(), CancellationToken.None);
        await service.StartAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CompleteAsync(
                created.Id,
                new CompleteGameRequest([
                    new CompleteGameScoreLineRequest(null, "Team A", 21, GameScoreLineResult.Win, 1),
                    new CompleteGameScoreLineRequest(null, "Team B", 21, GameScoreLineResult.Loss, 2)
                ]),
                CancellationToken.None));
    }

    [Fact]
    public async Task CancelAsync_blocks_non_host_and_prevents_joining()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            playerService.CancelAsync(created.Id, CancellationToken.None));

        var cancelled = await hostService.CancelAsync(created.Id, CancellationToken.None);

        Assert.Equal(GameStatus.Cancelled, cancelled.Status);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            playerService.JoinByCodeAsync(new JoinGameRequest(created.JoinCode), CancellationToken.None));
    }

    [Fact]
    public async Task LeaveAsync_allows_joined_non_host_and_rejects_host()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);
        await playerService.JoinAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            hostService.LeaveAsync(created.Id, CancellationToken.None));

        var left = await playerService.LeaveAsync(created.Id, CancellationToken.None);
        var joinedGames = await playerService.ListJoinedAsync(CancellationToken.None);

        Assert.False(left.IsJoined);
        Assert.Contains(left.Participants, participant =>
            participant.DisplayName == "Player" && participant.Status == GameParticipantStatus.Left);
        Assert.Empty(joinedGames);
    }

    [Fact]
    public async Task LeaveAsync_rejects_not_joined_player()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            playerService.LeaveAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task JoinAsync_reactivates_previously_left_participant()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);
        await playerService.JoinAsync(created.Id, CancellationToken.None);
        await playerService.LeaveAsync(created.Id, CancellationToken.None);

        var rejoined = await playerService.JoinAsync(created.Id, CancellationToken.None);

        Assert.True(rejoined.IsJoined);
        Assert.Equal(2, rejoined.Participants.Count);
        Assert.Contains(rejoined.Participants, participant =>
            participant.DisplayName == "Player" && participant.Status == GameParticipantStatus.Joined);
    }

    [Fact]
    public async Task RemoveParticipantAsync_is_host_only_and_hides_removed_participant()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);
        await playerService.JoinAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            playerService.RemoveParticipantAsync(created.Id, player.Id, CancellationToken.None));

        var updated = await hostService.RemoveParticipantAsync(created.Id, player.Id, CancellationToken.None);

        Assert.DoesNotContain(updated.Participants, participant => participant.PlayerProfileId == player.Id);
    }

    [Fact]
    public async Task RecycleJoinCodeAsync_replaces_join_code_for_host()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            playerService.RecycleJoinCodeAsync(created.Id, CancellationToken.None));

        var updated = await hostService.RecycleJoinCodeAsync(created.Id, CancellationToken.None);

        Assert.NotEqual(created.JoinCode, updated.JoinCode);
        Assert.Equal(Game.JoinCodeLength, updated.JoinCode.Length);
    }

    [Fact]
    public async Task MarkParticipantNoShowAsync_is_host_only_and_marks_participant_no_show()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);
        await playerService.JoinAsync(created.Id, CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            playerService.MarkParticipantNoShowAsync(created.Id, player.Id, CancellationToken.None));

        var updated = await hostService.MarkParticipantNoShowAsync(created.Id, player.Id, CancellationToken.None);

        Assert.Contains(updated.Participants, participant =>
            participant.PlayerProfileId == player.Id && participant.Status == GameParticipantStatus.NoShow);
    }

    [Fact]
    public async Task ListParticipantsAsync_returns_participants_for_visible_games()
    {
        var host = CreateProfile("host-user", "Host");
        var spectator = CreateProfile("spectator-user", "Spectator");
        var store = new FakeGameStore([host, spectator]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var spectatorService = new GameService(new TestCurrentUserService("spectator-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);

        var participants = await spectatorService.ListParticipantsAsync(created.Id, CancellationToken.None);

        Assert.NotNull(participants);
        var participant = Assert.Single(participants);
        Assert.Equal("Host", participant.DisplayName);
        Assert.Equal(GameParticipantStatus.Joined, participant.Status);
    }

    [Fact]
    public async Task Participant_changes_are_blocked_after_completion()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var store = new FakeGameStore([host, player]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 4), CancellationToken.None);
        await playerService.JoinAsync(created.Id, CancellationToken.None);
        await hostService.StartAsync(created.Id, CancellationToken.None);
        await hostService.CompleteAsync(created.Id, CompleteRequest(), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            hostService.RemoveParticipantAsync(created.Id, player.Id, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            hostService.MarkParticipantNoShowAsync(created.Id, player.Id, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            playerService.LeaveAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task JoinByCodeAsync_rejects_full_open_game()
    {
        var host = CreateProfile("host-user", "Host");
        var player = CreateProfile("player-user", "Player");
        var extraPlayer = CreateProfile("extra-user", "Extra");
        var store = new FakeGameStore([host, player, extraPlayer]);
        var hostService = new GameService(new TestCurrentUserService("host-user"), store);
        var playerService = new GameService(new TestCurrentUserService("player-user"), store);
        var extraPlayerService = new GameService(new TestCurrentUserService("extra-user"), store);
        var created = await hostService.CreateAsync(CreateRequest(maxPlayers: 2), CancellationToken.None);
        await playerService.JoinByCodeAsync(new JoinGameRequest(created.JoinCode), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            extraPlayerService.JoinByCodeAsync(new JoinGameRequest(created.JoinCode), CancellationToken.None));
    }

    private static CreateGameRequest CreateRequest(
        string title = "Open Gym",
        int maxPlayers = 4,
        GameVisibility visibility = GameVisibility.Public)
    {
        return new CreateGameRequest(
            title,
            "Court 1",
            DateTime.UtcNow.AddDays(1),
            "Bring water.",
            maxPlayers,
            visibility);
    }

    private static CompleteGameRequest CompleteRequest()
    {
        return new CompleteGameRequest([
            new CompleteGameScoreLineRequest(null, "Team A", 25, GameScoreLineResult.Win, 1),
            new CompleteGameScoreLineRequest(null, "Team B", 20, GameScoreLineResult.Loss, 2)
        ]);
    }

    private static PlayerProfile CreateProfile(string userId, string displayName)
    {
        return PlayerProfile.Create(
            userId,
            displayName,
            null,
            null,
            DateTime.UtcNow);
    }

    private sealed class TestCurrentUserService(string userId) : ICurrentUserService
    {
        public string UserId => userId;
    }

    private sealed class FakeGameStore(IReadOnlyCollection<PlayerProfile> profiles) : IGameStore
    {
        private readonly List<Game> _games = [];
        private readonly List<PlayerProfile> _profiles = profiles.ToList();

        public Task<PlayerProfile?> GetProfileByApplicationUserIdAsync(
            string applicationUserId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                _profiles.SingleOrDefault(
                    profile => profile.ApplicationUserId == applicationUserId));
        }

        public Task<IReadOnlyCollection<PlayerProfile>> GetProfilesByIdsAsync(
            IReadOnlyCollection<Guid> profileIds,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<PlayerProfile> result = _profiles
                .Where(profile => profileIds.Contains(profile.Id))
                .ToList();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesByIdsAsync(
            IReadOnlyCollection<Guid> groupIds,
            CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<Guid, string> result = new Dictionary<Guid, string>();
            return Task.FromResult(result);
        }

        public Task<Game?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(_games.SingleOrDefault(game => game.Id == id));
        }

        public Task<Game?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken)
        {
            return Task.FromResult(_games.SingleOrDefault(game => game.JoinCode == joinCode));
        }

        public Task<IReadOnlyCollection<Game>> ListPublicOpenAsync(CancellationToken cancellationToken)
        {
            IReadOnlyCollection<Game> result = _games
                .Where(game => game.Visibility == GameVisibility.Public && game.Status == GameStatus.Open)
                .ToList();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<Game>> ListHostedAsync(
            Guid hostProfileId,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<Game> result = _games
                .Where(game => game.HostProfileId == hostProfileId)
                .ToList();

            return Task.FromResult(result);
        }

        public Task<IReadOnlyCollection<Game>> ListJoinedAsync(
            Guid playerProfileId,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<Game> result = _games
                .Where(game => game.HostProfileId != playerProfileId
                    && game.HasJoinedOrNoShowParticipant(playerProfileId))
                .ToList();

            return Task.FromResult(result);
        }

        public Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken)
        {
            return Task.FromResult(_games.Any(game => game.JoinCode == joinCode));
        }

        public Task<bool> IsGroupMemberAsync(
            Guid groupId,
            Guid playerProfileId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(false);
        }

        public Task AddAsync(Game game, CancellationToken cancellationToken)
        {
            _games.Add(game);
            return Task.CompletedTask;
        }

        public Task AddParticipantAsync(
            GameParticipant participant,
            CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
