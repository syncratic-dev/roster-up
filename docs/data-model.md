# Data Model

This is the initial high-level model only. Tables and migrations should be added as product flows are implemented.

## Core Concepts

- User: authenticated account backed by ASP.NET Core Identity.
- PlayerProfile: volleyball profile for a user.
- Game: hosted volleyball session.
- GameParticipant: player signup for a game.
- Team: generated or assigned team within a game.
- GameResult: scores and outcomes for a completed game.
- RankingSnapshot: ranking value at a point in time.
- Group: recurring set of players.
- Event: scheduled group or open session.
- AvailabilityPoll: availability collection for an event or proposed time.

## Implemented Tables

### PlayerProfile

- One volleyball profile per authenticated application user.
- Current fields include display name, location, bio, created timestamp, and updated timestamp.

### Game

- Hosted volleyball session.
- Current fields include host profile id, title, location, scheduled start, notes, max players, join code, status, visibility, started timestamp, completed timestamp, created timestamp, and updated timestamp.
- Join code is unique.
- Existing games default to public visibility.

Game statuses:

- `Open`: joinable if not full.
- `Locked`: not joinable; host can unlock or start.
- `InProgress`: currently being played.
- `Completed`: finished and has score data.
- `Cancelled`: inactive.

Game visibility:

- `Public`: appears in the open games list while open.
- `Unlisted`: hidden from open games list but accessible by join code.
- `Private`: visible only to host and participants for now.

### GameParticipant

- Structured participation record connecting a player profile to a game.
- Host is added as a participant when the game is created.
- `(GameId, PlayerProfileId)` is unique.
- Current fields include status, joined timestamp, and updated timestamp.
- Players who leave are kept as participant records with `Left` status instead of deleting the row.
- If a player who previously left rejoins, the existing participant record is reactivated.

Participant statuses:

- `Joined`: active participant and eligible for future team generation.
- `Left`: player left before play started.
- `Removed`: host removed the player.
- `NoShow`: host marked the player absent.

### GameResult

- One final result per completed game.
- Records the game id, profile that recorded the result, and created timestamp.
- `GameId` is unique to block completing a game twice at the database level.

### GameScoreLine

- Score line belonging to a game result.
- Current score entry uses two score lines, usually `Team A` and `Team B`.
- Fields include nullable future `TeamId`, display label, score value, result, and sort order.
- `TeamId` is nullable because teams are not implemented yet.

Score line results:

- `Win`
- `Loss`

Draws are not supported for volleyball results.

## Future Model Compatibility

- Persisted teams can later be connected through `GameScoreLine.TeamId`.
- Team generation can query `GameParticipant` rows with `Joined` status.
- Ranking updates can later consume completed `GameResult` records.
- Attendance/ranking logic can later use `NoShow`, `Left`, and `Removed` participant statuses.
- Private game invitations can later extend visibility rules without replacing `GameVisibility`.

## Storage

PostgreSQL is hosted on Supabase. EF Core with Npgsql will manage application tables and Identity tables.
