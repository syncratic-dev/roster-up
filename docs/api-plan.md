# API Plan

## Current Foundation

- `GET /`: basic API status response.
- `GET /health`: health check endpoint.
- `/api/auth/*`: ASP.NET Core Identity API endpoints for email/password account foundation.

## Current Auth Endpoints

- `GET /api/auth/me`: returns current authenticated user summary.
- `POST /api/auth/logout`: signs out the current user.
- ASP.NET Core Identity maps registration and login endpoints under `/api/auth/*`.

## Current Profile Endpoints

- `GET /api/profiles/me`: returns the current user's player profile.
- `PUT /api/profiles/me`: creates or updates the current user's player profile.
- `GET /api/profiles/{id}`: returns a player profile by id.

## Current Game Endpoints

- `GET /api/games`: returns default browse list of public open games.
- `GET /api/games/hosted`: returns games hosted by the current user's profile.
- `GET /api/games/joined`: returns games joined by the current user's profile, excluding games they host.
- `GET /api/games/{id}`: returns visible game details by id.
- `GET /api/games/code/{joinCode}`: returns visible game details by join code.
- `POST /api/games`: creates a game and adds the host as a participant.
- `PUT /api/games/{id}`: host-only game metadata update.
- `POST /api/games/join`: joins a game by code.
- `POST /api/games/{id}/join`: joins a public game by id.
- `POST /api/games/{id}/leave`: leaves a joined game as a non-host participant.
- `GET /api/games/{id}/participants`: returns participants for a visible game.
- `DELETE /api/games/{id}/participants/{playerProfileId}`: host-only participant removal.
- `POST /api/games/{id}/participants/{playerProfileId}/no-show`: host-only no-show marking.
- `POST /api/games/{id}/lock`: host-only lifecycle action.
- `POST /api/games/{id}/unlock`: host-only lifecycle action.
- `POST /api/games/{id}/start`: host-only lifecycle action.
- `POST /api/games/{id}/complete`: host-only completion action with score entry.
- `POST /api/games/{id}/cancel`: host-only lifecycle action.

### Create/Update Game Request

```json
{
  "title": "Open Gym",
  "location": "Court 1",
  "scheduledStartUtc": "2026-06-15T23:00:00Z",
  "notes": "Bring water.",
  "maxPlayers": 8,
  "visibility": "Public"
}
```

Visibility values:

- `Public`
- `Unlisted`
- `Private`

### Complete Game Request

```json
{
  "scoreLines": [
    {
      "teamId": null,
      "displayLabel": "Team A",
      "score": 25,
      "result": "Win",
      "sortOrder": 1
    },
    {
      "teamId": null,
      "displayLabel": "Team B",
      "score": 20,
      "result": "Loss",
      "sortOrder": 2
    }
  ]
}
```

Completion rules:

- Exactly two score lines are required for now.
- One score line must be `Win`.
- One score line must be `Loss`.
- Winning score must be higher.
- Draws are rejected.

### Participant Response

```json
{
  "id": "participant-id",
  "playerProfileId": "profile-id",
  "displayName": "Avery",
  "location": "Toronto",
  "status": "Joined",
  "joinedAtUtc": "2026-06-15T22:30:00Z",
  "updatedAtUtc": "2026-06-15T22:30:00Z"
}
```

Participant status values:

- `Joined`
- `Left`
- `Removed`
- `NoShow`

Participant rules:

- Join uses the authenticated user's player profile.
- Leave uses the authenticated user's player profile.
- Remove and no-show actions are host-only.
- Hosts cannot leave or remove themselves.
- Completed and cancelled games do not allow participant changes.
- Rejoining after `Left` reactivates the existing participant record.

## Current Visibility Behavior

- Public open games appear in `GET /api/games`.
- Unlisted games do not appear in `GET /api/games`, but can be joined by code.
- Private games are only visible to host and participants for now.
- Inaccessible private/unlisted detail lookups return not found behavior rather than leaking details.

## Planned Areas

- Auth: registration, login, logout, external Google login.
- Profiles: get and update player profile.
- Teams: generate balanced teams for a game.
- Results: submit game results.
- Rankings: view rankings and update from results.
- Groups: create groups and manage members.
- Schedule: create events and manage availability polls.

Endpoint shapes should be added with the relevant application use cases, not before.
