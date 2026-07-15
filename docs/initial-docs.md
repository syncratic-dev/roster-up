# Volleyball Networking App — Product & Technical Proposal

## 1. Executive Summary

The proposed application is a volleyball networking, ranking, scheduling, and team-balancing platform.

The core purpose is to let volleyball players create profiles, participate in games, record results, and build a dynamic ranking based on their playing history. Players, hosts, and coordinators can create games, invite participants, enter results, and organize recurring or one-off events.

The application is designed for several volleyball contexts:

* Casual drop-in games
* Recreational leagues
* Competitive leagues
* Private groups
* Coordinator-managed games
* Player-hosted games where the official coordinator does not use the app

The long-term vision is to become a centralized platform for volleyball players to find games, meet other players, organize teams, track progress, and schedule events.

---

# 2. Product Goals

## Primary Goals

1. Allow players to create a volleyball profile.
2. Track wins, losses, games played, and ranking history.
3. Allow players or coordinators to host games.
4. Allow hosts to invite players to games.
5. Generate player ranking changes based on match results and opponent/team strength.
6. Automatically sort players into balanced teams based on ranking.
7. Support recurring and non-recurring volleyball groups.
8. Allow hosts to schedule events and collect availability votes.
9. Let players network with each other and discover games.

## Secondary Goals

1. Support different play types: casual, recreational, competitive.
2. Let users manage availability.
3. Let hosts broadcast scheduling polls.
4. Let coordinators manage players on behalf of a league or group.
5. Provide auditability so rankings cannot be easily manipulated.
6. Support future features like messaging, payments, league tables, tournaments, and public player profiles.

---

# 3. Target Users

## Player

A regular user who plays volleyball, joins games, tracks results, and builds a ranking.

Key actions:

* Create profile
* Join games
* Accept invites
* Submit availability
* View ranking
* View game history
* Connect with other players
* Join groups
* Vote on event days

## Host

A player or organizer who creates a game or event.

Key actions:

* Create game
* Invite players
* Manage attendees
* Enter scores
* Finalize results
* Generate teams
* Create scheduling polls
* Manage one-off or recurring events

## Coordinator

A more trusted organizer who may manage games on behalf of players, leagues, or groups.

Key actions:

* Create groups
* Manage recurring games
* Add or invite players
* Enter results
* Finalize matches
* Override incorrect submissions
* Manage schedules
* Coordinate availability

## Admin

Internal application administrator.

Key actions:

* Manage reported games
* Resolve disputes
* Review suspicious ranking activity
* Manage users
* Manage app-wide settings
* Moderate public content

---

# 4. Core Feature Areas

## 4.1 Player Profiles

Each player should have a volleyball profile separate from their authentication account.

Profile fields:

* Display name
* Profile photo
* Location or home city
* Preferred positions
* Skill level self-assessment
* Play style: casual, rec, competitive
* Availability preferences
* Ranking
* Ranking history
* Games played
* Wins
* Losses
* Groups joined
* Hosted games
* Bio
* Contact/networking preferences

Important distinction:

The authentication user is the login identity. The player profile is the volleyball identity.

---

## 4.2 Game Hosting

Any player should be able to host a game.

A hosted game represents an organized volleyball session where players can be invited, teams can be created, scores can be entered, and rankings can be affected.

Game types:

* Casual
* Recreational
* Competitive
* League
* Tournament
* Private drop-in
* Public drop-in

Game host abilities:

* Create a game
* Set date, time, location, and visibility
* Invite players
* Allow join requests
* Lock player list
* Generate balanced teams
* Enter scores
* Finalize match result
* Submit ranking-impacting results

Important rule:

A host does not need to be an official coordinator. This allows players to track rankings even when the real-world organizer is not using the app.

---

## 4.3 Groups

Groups are collections of players who commonly play together.

Examples:

* Sunday Drop-In Volleyball
* Wednesday Rec League
* Competitive Beach Group
* Work Volleyball Club
* Private Friend Group

Group features:

* Group name
* Description
* Privacy level
* Members
* Hosts/coordinators
* Recurring schedule
* Default location
* Skill level range
* Gender/team-balance preferences
* Member invite links
* Group announcements
* Scheduling polls

Group visibility:

* Public: discoverable by anyone
* Private: invite only
* Unlisted: join by link only

---

## 4.4 Team Sorting

Hosts can automatically generate teams based on player rankings and optional constraints.

Inputs:

* Registered players
* Player rankings
* Number of teams
* Team size
* Gender balance preference
* Position balance preference
* Optional manual locks
* Optional friends/separation rules
* Optional attendance status

Output:

* Balanced teams
* Estimated team strength
* Ranking spread
* Warnings if teams are uneven
* Option to reshuffle

Initial algorithm:

1. Sort players by ranking.
2. Use a snake draft distribution.
3. Calculate team average rating.
4. Apply swap optimization to reduce rating variance.
5. Apply optional constraints such as gender balance or position coverage.
6. Allow host manual adjustment before finalizing.

Example:

If there are 12 players and 2 teams, the app creates two teams with similar average ranking scores rather than randomly assigning players.

---

## 4.5 Ranking System

The app should generate a player ranking based on historical results.

The ranking should account for:

* Whether the player won or lost
* Strength of teammates
* Strength of opponents
* Game type
* Match format
* Number of players
* Confidence level
* New player uncertainty
* Result reliability
* Host trust level

Recommended initial model:

Use an Elo-style team rating system for MVP, then evolve toward a Glicko-style or TrueSkill-inspired system later.

Why Elo-style first:

* Easier to explain
* Easier to build
* Easier to debug
* Easier for users to trust
* Works well enough for early MVP

Suggested player rating fields:

* Current rating
* Rating deviation/confidence
* Games played
* Wins
* Losses
* Last rating update
* Peak rating
* Lowest rating
* Rating by category: casual, rec, competitive

Suggested default starting ratings:

* New player: 1000
* Beginner estimate: 800
* Intermediate estimate: 1000
* Advanced estimate: 1200
* Competitive estimate: 1400

The app should avoid over-trusting self-assessed skill. Self-assessment can help seed the initial rating, but actual game results should quickly become more important.

---

## 4.6 Ranking Impact Rules

Each completed game should produce a ranking impact.

A ranking update should consider:

* Winning team average rating
* Losing team average rating
* Expected result
* Actual result
* Player confidence
* Game type
* Match reliability
* Whether the result was disputed
* Whether the game was hosted by a trusted coordinator

Example:

If a low-rated team beats a high-rated team, the low-rated players gain more ranking points.

If a high-rated team beats a low-rated team, the high-rated players gain fewer ranking points.

Ranking impact should be lower for casual games and higher for competitive games.

Suggested multipliers:

* Casual: 0.5x
* Recreational: 1.0x
* Competitive: 1.25x
* League/Tournament: 1.5x

The app should also support “unranked games” so players can organize games without affecting rankings.

---

## 4.7 Score Entry and Result Verification

Because rankings can be manipulated, result entry needs guardrails.

MVP result flow:

1. Host enters final score.
2. Players are notified.
3. Result enters a pending confirmation period.
4. If no dispute is raised, result becomes final.
5. Ranking updates are applied.

Optional confirmation rules:

* Host-only confirmation for casual games
* Majority confirmation for ranked games
* Coordinator confirmation for league games
* Admin review for disputed games

Dispute flow:

1. Player disputes result.
2. Game status changes to disputed.
3. Ranking update is paused or reversed.
4. Host/coordinator/admin resolves the issue.
5. Final result is confirmed.

---

## 4.8 Scheduling

Scheduling allows hosts and groups to organize volleyball events.

Event types:

* One-time game
* Recurring game
* Availability poll
* League game
* Tournament game
* Practice session

Event fields:

* Title
* Description
* Date
* Start time
* End time
* Location
* Group
* Host
* Max players
* Waitlist
* Skill level range
* Visibility
* Ranked/unranked
* RSVP status

RSVP statuses:

* Invited
* Going
* Maybe
* Not going
* Waitlisted
* Declined
* Removed

---

## 4.9 Availability Voting

For occasional games, hosts can create a poll where players vote on which dates they can play.

Example use case:

A group plays every two weeks, but the day changes depending on player availability.

Flow:

1. Host creates availability poll.
2. Host selects possible dates/times.
3. Players vote for all options they can attend.
4. The app shows the number of available players for each option.
5. Host selects the final date.
6. Event is created from the winning option.
7. Players who voted for that option are added or invited.

Optional rule:

First X players who voted for the selected date are automatically accepted. Others are waitlisted.

This supports limited-capacity games.

Example:

If the host needs 12 players and 20 people voted for Thursday, the first 12 eligible players can be selected, while the remaining 8 are waitlisted.

---

## 4.10 Networking

Players should be able to discover and connect with other players.

Networking features:

* Search players by name, location, ranking, skill level, or position
* Send connection requests
* Invite connected players to games
* View mutual groups
* View public game history
* Message players or send event invites
* Set privacy preferences

Privacy should be built in early.

Players should control:

* Whether their profile is public
* Whether their ranking is public
* Whether they can be invited by non-connections
* Whether they appear in player search
* Whether their game history is public

---

# 5. Functional Requirements

## Account and Authentication

The system must allow users to:

* Register
* Log in
* Log out
* Use Google SSO
* Optionally use email/password login
* Reset password
* Confirm email
* Manage profile
* Delete or deactivate account

Recommended approach:

Use ASP.NET Core Identity as the application identity system, with Google OAuth as an external login provider.

This gives the app control over roles, claims, permissions, and application-specific user data while still supporting SSO.

---

## Player Profile Requirements

The system must allow players to:

* Create a volleyball profile
* Edit their profile
* Upload a photo
* Set preferred positions
* Set self-assessed skill
* Set play preferences
* Set availability
* View ranking
* View ranking history
* View game history

---

## Game Requirements

The system must allow hosts to:

* Create games
* Invite players
* Accept or reject join requests
* Set max players
* Mark attendance
* Generate teams
* Enter scores
* Submit results
* Finalize games
* Cancel games

The system must allow players to:

* Accept invites
* Decline invites
* Join public games
* Request to join private games
* View teams
* View results
* Dispute results

---

## Group Requirements

The system must allow users to:

* Create groups
* Invite members
* Join public groups
* Request to join private groups
* Leave groups
* Assign group roles
* Create group events
* Create group polls
* View group schedule

Group roles:

* Owner
* Coordinator
* Host
* Member

---

## Scheduling Requirements

The system must allow hosts to:

* Create one-time events
* Create recurring events
* Create availability polls
* Set RSVP deadlines
* Set capacity limits
* Select final event dates
* Notify players
* Manage waitlists

Players must be able to:

* Set general availability
* Vote on date options
* RSVP to events
* Join waitlists
* View upcoming games

---

## Ranking Requirements

The system must:

* Store player ratings
* Store game results
* Calculate ranking changes
* Maintain ranking history
* Support ranked and unranked games
* Support different ranking categories
* Prevent duplicate ranking submissions
* Handle disputes
* Provide audit history

Ranking categories:

* Overall
* Casual
* Recreational
* Competitive
* League-specific, future enhancement

---

# 6. Non-Functional Requirements

## Performance

The system should support:

* Fast player search
* Fast game browsing
* Fast team generation
* Efficient ranking calculations
* Pagination for large lists
* Background jobs for heavy calculations

## Security

The system should include:

* Secure authentication
* Role-based authorization
* Input validation
* Rate limiting
* Audit logs
* Protection against result manipulation
* Secure file uploads
* Privacy controls

## Reliability

The system should include:

* Database backups
* Error logging
* Retryable background jobs
* Transactional ranking updates
* Idempotent result finalization
* Soft deletes for important records

## Scalability

The system should be designed so these features can scale independently:

* Player profiles
* Game hosting
* Ranking calculations
* Scheduling
* Notifications
* Search

## Maintainability

The system should use:

* Clean architecture
* Strong domain boundaries
* Service classes for business logic
* DTOs for API requests/responses
* EF Core migrations
* Automated tests
* API documentation

---

# 7. Recommended Tech Stack

## Frontend

* React
* TypeScript
* Tailwind CSS
* shadcn/ui
* TanStack Query
* React Hook Form
* Zod
* React Router or TanStack Router
* Vite

## Backend

* .NET 10 Web API
* ASP.NET Core Identity
* Entity Framework Core
* Npgsql PostgreSQL provider
* FluentValidation
* Hangfire or Quartz.NET for background jobs
* SignalR for real-time updates, future enhancement

## Database

* PostgreSQL hosted on Supabase
* EF Core migrations
* UUID primary keys
* JSONB where useful
* PostGIS later if location-based search becomes important

## Infrastructure

* Supabase Postgres
* Backend hosted on Azure App Service, Render, Fly.io, Railway, or similar
* Frontend hosted on Vercel, Netlify, Azure Static Web Apps, or similar
* Object storage for profile photos
* Email provider for notifications

---

# 8. Architecture Overview

## High-Level Architecture

React frontend communicates with the .NET API.

The .NET API owns:

* Authentication
* Authorization
* Business rules
* Ranking calculations
* Team generation
* Scheduling
* Result verification
* Notifications
* Database access

Postgres stores:

* Users
* Profiles
* Games
* Groups
* Rankings
* Events
* Polls
* Votes
* Audit records

Recommended architecture:

* React SPA
* .NET Web API
* PostgreSQL database
* Background job processor
* Notification service
* Optional real-time service

---

## Backend Layering

Use a clean modular architecture.

Suggested projects:

```text
VolleyballApp.Api
VolleyballApp.Application
VolleyballApp.Domain
VolleyballApp.Infrastructure
VolleyballApp.Tests
```

## Domain Layer

Contains core business models and rules.

Examples:

* Player
* Game
* Team
* MatchResult
* Rating
* Group
* Event
* AvailabilityPoll

## Application Layer

Contains use cases.

Examples:

* CreateGame
* InvitePlayer
* GenerateTeams
* SubmitScore
* FinalizeResult
* CalculateRatingChange
* CreateAvailabilityPoll
* VoteOnPoll

## Infrastructure Layer

Contains external concerns.

Examples:

* EF Core database context
* Email provider
* File storage
* Background jobs
* OAuth integrations

## API Layer

Contains controllers or minimal API endpoints.

Examples:

* Auth endpoints
* Profile endpoints
* Game endpoints
* Group endpoints
* Schedule endpoints
* Ranking endpoints

---

# 9. Suggested Frontend Structure

```text
src/
  app/
    router.tsx
    providers.tsx
  components/
    ui/
    layout/
    forms/
    shared/
  features/
    auth/
    profiles/
    games/
    groups/
    rankings/
    scheduling/
    networking/
  lib/
    apiClient.ts
    queryClient.ts
    validation.ts
  pages/
    DashboardPage.tsx
    ProfilePage.tsx
    GamesPage.tsx
    GameDetailsPage.tsx
    GroupsPage.tsx
    GroupDetailsPage.tsx
    SchedulePage.tsx
    RankingsPage.tsx
```

Recommended frontend principles:

* Use feature folders.
* Keep API calls close to features.
* Use TanStack Query for server state.
* Use React Hook Form and Zod for forms.
* Use shadcn/ui for consistent components.
* Keep authorization-aware UI centralized.

---

# 10. Suggested Backend Structure

```text
src/
  VolleyballApp.Api/
    Endpoints/
    Middleware/
    Program.cs

  VolleyballApp.Application/
    Games/
    Groups/
    Rankings/
    Scheduling/
    Profiles/
    Common/

  VolleyballApp.Domain/
    Entities/
    Enums/
    ValueObjects/
    Services/

  VolleyballApp.Infrastructure/
    Persistence/
    Identity/
    Email/
    Storage/
    Jobs/

tests/
  VolleyballApp.UnitTests/
  VolleyballApp.IntegrationTests/
```

---

# 11. Data Model Overview

## Identity Tables

Handled by ASP.NET Core Identity.

Main identity concepts:

* Users
* Roles
* Claims
* Logins
* Tokens

Application roles:

* Admin
* Coordinator
* Player

Group-level roles should not rely only on global Identity roles. A user can be a coordinator in one group and a regular player in another.

---

## Core Tables

### users

Managed by ASP.NET Core Identity.

### player_profiles

Represents the volleyball profile.

Fields:

* id
* user_id
* display_name
* bio
* profile_photo_url
* city
* province_state
* country
* preferred_positions
* self_assessed_skill
* profile_visibility
* created_at
* updated_at

### player_ratings

Stores current rating per player and category.

Fields:

* id
* player_id
* rating_category
* rating_value
* rating_deviation
* games_played
* wins
* losses
* peak_rating
* lowest_rating
* last_updated_at

### rating_history

Stores every rating change.

Fields:

* id
* player_id
* game_id
* match_id
* rating_category
* previous_rating
* new_rating
* rating_delta
* reason
* created_at

### groups

Stores volleyball groups.

Fields:

* id
* name
* description
* visibility
* default_location_id
* owner_player_id
* created_at
* updated_at

### group_members

Stores group membership and group-level roles.

Fields:

* id
* group_id
* player_id
* role
* status
* joined_at

Roles:

* Owner
* Coordinator
* Host
* Member

Statuses:

* Invited
* Active
* Removed
* Left
* Banned

### locations

Stores places where games happen.

Fields:

* id
* name
* address_line_1
* address_line_2
* city
* province_state
* country
* postal_code
* latitude
* longitude
* notes

### games

Stores hosted games or volleyball sessions.

Fields:

* id
* title
* description
* host_player_id
* group_id
* location_id
* game_type
* ranking_mode
* visibility
* status
* starts_at
* ends_at
* max_players
* created_at
* updated_at

Game types:

* Casual
* Recreational
* Competitive
* League
* Tournament

Ranking modes:

* Ranked
* Unranked

Game statuses:

* Draft
* Open
* Locked
* InProgress
* Completed
* Finalized
* Cancelled
* Disputed

### game_participants

Stores players registered for a game.

Fields:

* id
* game_id
* player_id
* status
* invited_by_player_id
* checked_in_at
* created_at

Statuses:

* Invited
* Requested
* Accepted
* Declined
* Waitlisted
* CheckedIn
* Removed
* NoShow

### teams

Stores teams within a game.

Fields:

* id
* game_id
* name
* seed
* estimated_rating
* created_at

### team_players

Stores which players are on which team.

Fields:

* id
* team_id
* player_id

### matches

A game may contain one or more matches.

Fields:

* id
* game_id
* match_number
* status
* created_at
* finalized_at

Statuses:

* Pending
* Submitted
* Confirmed
* Disputed
* Finalized

### match_teams

Stores team scores in a match.

Fields:

* id
* match_id
* team_id
* score
* result

Results:

* Win
* Loss
* Draw

### result_confirmations

Stores player confirmation or dispute responses.

Fields:

* id
* match_id
* player_id
* confirmation_status
* comment
* created_at

Statuses:

* Confirmed
* Disputed
* Abstained

### availability_polls

Stores scheduling polls.

Fields:

* id
* group_id
* host_player_id
* title
* description
* max_selected_players
* status
* closes_at
* created_at

Statuses:

* Draft
* Open
* Closed
* ConvertedToEvent
* Cancelled

### availability_poll_options

Stores possible dates/times.

Fields:

* id
* poll_id
* starts_at
* ends_at
* location_id
* capacity

### availability_votes

Stores player votes.

Fields:

* id
* poll_option_id
* player_id
* vote_status
* created_at

Vote statuses:

* Available
* Maybe
* NotAvailable

### events

Represents scheduled volleyball events.

Fields:

* id
* group_id
* game_id
* title
* description
* starts_at
* ends_at
* location_id
* recurrence_rule
* status
* created_at

### notifications

Stores app notifications.

Fields:

* id
* recipient_player_id
* type
* title
* message
* related_entity_type
* related_entity_id
* read_at
* created_at

### audit_logs

Stores important changes.

Fields:

* id
* actor_user_id
* action
* entity_type
* entity_id
* before_json
* after_json
* created_at

---

# 12. Relationship Summary

Important relationships:

* One user has one player profile.
* One player can host many games.
* One group has many members.
* One group has many games.
* One game has many participants.
* One game can have many teams.
* One team has many players.
* One game can have many matches.
* One match has multiple team scores.
* One player has many rating history records.
* One group can have many scheduling polls.
* One poll has many date options.
* One poll option has many votes.

---

# 13. API Layout

## Auth

```text
POST   /api/auth/register
POST   /api/auth/login
POST   /api/auth/logout
GET    /api/auth/me
POST   /api/auth/external/google
POST   /api/auth/refresh
```

## Profiles

```text
GET    /api/profiles/me
PUT    /api/profiles/me
GET    /api/profiles/{playerId}
GET    /api/profiles/search
```

## Rankings

```text
GET    /api/rankings/me
GET    /api/rankings/player/{playerId}
GET    /api/rankings/leaderboard
GET    /api/rankings/history/{playerId}
```

## Groups

```text
POST   /api/groups
GET    /api/groups
GET    /api/groups/{groupId}
PUT    /api/groups/{groupId}
POST   /api/groups/{groupId}/invite
POST   /api/groups/{groupId}/join-request
POST   /api/groups/{groupId}/members/{playerId}/role
DELETE /api/groups/{groupId}/members/{playerId}
```

## Games

```text
POST   /api/games
GET    /api/games
GET    /api/games/{gameId}
PUT    /api/games/{gameId}
POST   /api/games/{gameId}/invite
POST   /api/games/{gameId}/join
POST   /api/games/{gameId}/leave
POST   /api/games/{gameId}/lock
POST   /api/games/{gameId}/cancel
```

## Teams

```text
POST   /api/games/{gameId}/teams/generate
GET    /api/games/{gameId}/teams
PUT    /api/games/{gameId}/teams
```

## Matches and Results

```text
POST   /api/games/{gameId}/matches
POST   /api/matches/{matchId}/scores
POST   /api/matches/{matchId}/confirm
POST   /api/matches/{matchId}/dispute
POST   /api/matches/{matchId}/finalize
```

## Scheduling

```text
POST   /api/groups/{groupId}/polls
GET    /api/groups/{groupId}/polls
POST   /api/polls/{pollId}/options
POST   /api/polls/{pollId}/vote
POST   /api/polls/{pollId}/select-option
POST   /api/polls/{pollId}/convert-to-event
```

## Events

```text
POST   /api/events
GET    /api/events
GET    /api/events/{eventId}
PUT    /api/events/{eventId}
POST   /api/events/{eventId}/rsvp
DELETE /api/events/{eventId}
```

## Networking

```text
GET    /api/players/search
POST   /api/connections/request
POST   /api/connections/{connectionId}/accept
POST   /api/connections/{connectionId}/decline
GET    /api/connections
```

---

# 14. Key User Flows

## Flow 1: Player Creates Profile

1. User signs up.
2. User confirms email or uses Google login.
3. User creates player profile.
4. User selects skill level, position, location, and play preferences.
5. System creates initial player rating.
6. User lands on dashboard.

---

## Flow 2: Host Creates Game

1. Host creates game.
2. Host sets date, time, location, type, and ranked/unranked mode.
3. Host invites players or opens public join requests.
4. Players accept or request to join.
5. Host locks player list.
6. Host generates teams.
7. Game is played.
8. Host enters result.
9. Players confirm or dispute.
10. Ranking updates are applied after finalization.

---

## Flow 3: Team Generation

1. Host opens game.
2. Host chooses number of teams.
3. Host chooses constraints.
4. System loads accepted players and current ratings.
5. System generates balanced teams.
6. Host reviews teams.
7. Host can reshuffle or manually adjust.
8. Host finalizes teams.

---

## Flow 4: Availability Poll

1. Host creates poll for a group.
2. Host adds possible dates.
3. Group members vote on availability.
4. System ranks options by available players.
5. Host selects final option.
6. Event is created.
7. First X available players are accepted if capacity is limited.
8. Remaining players are waitlisted.

---

## Flow 5: Ranking Update

1. Match result is finalized.
2. System calculates team average ratings.
3. System calculates expected outcome.
4. System calculates rating delta.
5. System applies game-type multiplier.
6. System updates player ratings in a transaction.
7. System writes rating history records.
8. System notifies players of rating changes.

---

# 15. Ranking Algorithm MVP

## Initial Rating

Each new player receives a starting rating.

Suggested values:

* New/default: 1000
* Beginner: 800
* Intermediate: 1000
* Advanced: 1200
* Competitive: 1400

## Team Rating

Team rating is the average rating of all players on the team.

Example:

```text
Team A average = 1080
Team B average = 1010
```

## Expected Score

Use an Elo-style expected result formula.

```text
ExpectedA = 1 / (1 + 10 ^ ((TeamBRating - TeamARating) / 400))
```

## Rating Change

```text
Delta = K * (ActualResult - ExpectedResult) * GameTypeMultiplier
```

Suggested K values:

* New players: 40
* Normal players: 24
* Established players: 16

Suggested game type multipliers:

* Casual: 0.5
* Recreational: 1.0
* Competitive: 1.25
* League/Tournament: 1.5

## MVP Simplification

All players on the same team receive the same rating delta.

## Future Improvement

Later, the app can account for:

* Individual performance
* Position played
* Attendance reliability
* Margin of victory
* Team size differences
* Player confidence rating
* League-specific ratings
* Sand vs indoor ratings
* Co-ed vs men’s/women’s divisions

---

# 16. Authorization Model

## Global Roles

* Admin
* User

## App-Level Capabilities

Most capabilities should be based on ownership and membership rather than global roles.

Examples:

A user can edit a game if:

* They created the game.
* They are a host assigned to the game.
* They are a coordinator in the game’s group.
* They are an admin.

A user can finalize a result if:

* They are the game host.
* They are a group coordinator.
* They are an admin.

A user can view a private group if:

* They are a member.
* They were invited.
* They are an admin.

---

# 17. Privacy and Trust

## Privacy Controls

Players should be able to control:

* Public profile visibility
* Ranking visibility
* Game history visibility
* Whether non-connections can invite them
* Whether they appear in search
* Whether groups can show them publicly

## Trust Controls

The system should reduce ranking abuse through:

* Result confirmation
* Dispute flow
* Audit logs
* Host trust scoring
* Admin review
* Ranking impact limits
* Suspicious activity detection

Examples of suspicious activity:

* Same players repeatedly creating ranked games with unusual outcomes
* One host always entering results that benefit the same player
* Very high rating changes from casual games
* Frequent disputes
* Repeated no-shows

---

# 18. MVP Scope

## MVP Should Include

* User registration and login
* Google SSO
* Player profile
* Player rating
* Create game
* Invite players
* Join game
* Generate balanced teams
* Enter scores
* Confirm/finalize results
* Update rankings
* Create groups
* Group membership
* Create basic events
* RSVP to events
* Simple availability poll
* Basic player search
* Notifications inside the app

## MVP Should Not Include Initially

* Full chat/messaging
* Payments
* Advanced tournament brackets
* Native mobile app
* Push notifications
* Complex league management
* Public marketplace of all games
* Deep analytics
* TrueSkill-level ranking complexity
* Real-time live scoring

---

# 19. Suggested Roadmap

## Phase 1: Foundation

* Project setup
* Authentication
* Database schema
* Player profiles
* Basic authorization
* Basic dashboard

## Phase 2: Games and Participants

* Create games
* Invite players
* Join/leave games
* Attendance status
* Game details page

## Phase 3: Rankings

* Initial rating system
* Match result entry
* Rating calculation
* Rating history
* Leaderboard

## Phase 4: Team Sorting

* Generate teams
* Rating-based balancing
* Manual team adjustment
* Save team assignments

## Phase 5: Groups and Scheduling

* Groups
* Group membership
* Events
* RSVPs
* Availability polls

## Phase 6: Trust, Moderation, and Polish

* Result confirmation
* Disputes
* Audit logs
* Admin tools
* Notifications
* Privacy settings

## Phase 7: Advanced Features

* Player networking
* Public game discovery
* Messaging
* League tools
* Tournament brackets
* Mobile app
* Advanced ranking model

---

# 20. Key Risks and Mitigations

## Risk: Ranking Manipulation

Players may create fake or low-quality games to boost rankings.

Mitigation:

* Require result confirmation.
* Add dispute flow.
* Track host trust.
* Reduce ranking impact for casual games.
* Add admin review for suspicious results.

## Risk: Ranking Feels Unfair

Players may not understand why their rating changed.

Mitigation:

* Show rating explanation after each game.
* Show expected result.
* Show rating delta.
* Keep MVP algorithm simple.
* Avoid overcomplicated hidden formulas early.

## Risk: Coordinators Do Not Adopt the App

If official coordinators do not participate, players may still want rankings.

Mitigation:

* Allow any player to host a game.
* Allow player-created groups.
* Allow unofficial game tracking.
* Make joining and confirming results easy.

## Risk: Scheduling Complexity

Recurring games, polls, capacity, and waitlists can become complex.

Mitigation:

* Start with one-time events and simple polls.
* Add recurring rules later.
* Keep capacity/waitlist rules simple in MVP.

## Risk: Privacy Concerns

Players may not want rankings or history visible.

Mitigation:

* Add privacy settings early.
* Default sensitive profile details to private or connections-only.
* Let users control discoverability.

---

# 21. Recommended Initial Screens

## Public Screens

* Landing page
* Login
* Register
* Public player profile, optional
* Public group page, optional

## Authenticated Screens

* Dashboard
* My Profile
* My Ranking
* Game List
* Game Details
* Create Game
* Team Generator
* Enter Score
* Groups
* Group Details
* Create Group
* Schedule
* Availability Poll
* Player Search
* Notifications
* Settings

## Admin Screens

* User management
* Disputed games
* Reported profiles
* Audit logs
* Suspicious ranking activity

---

# 22. Dashboard Concept

The user dashboard should show:

* Upcoming games
* Pending invites
* Current rating
* Recent rating changes
* Recent games
* Groups
* Availability polls needing response
* Recommended players or games
* Notifications

---

# 23. Recommended Decisions

## Use .NET 10

Use .NET 10 for a new build because it gives a longer support window than .NET 9.

## Use ASP.NET Core Identity

Use ASP.NET Core Identity as the application’s identity system.

Support:

* Email/password login
* Google external login
* Roles
* Claims
* Password reset
* Email confirmation

Avoid splitting ownership between Supabase Auth and ASP.NET Identity unless there is a clear reason.

## Use Supabase as Postgres

Use Supabase primarily as the managed PostgreSQL provider.

The backend should be the main access layer for application data. This keeps ranking rules, authorization, and audit logic centralized.

## Build Ranking as a Domain Service

Ranking should not be scattered across controllers.

Create a dedicated service:

```text
IRatingService
```

Responsibilities:

* Calculate expected result
* Calculate rating delta
* Apply game multipliers
* Update player ratings
* Write rating history

## Build Team Sorting as a Domain Service

Create a dedicated service:

```text
ITeamGenerationService
```

Responsibilities:

* Load eligible players
* Sort by rating
* Generate balanced teams
* Apply constraints
* Return estimated team strength

---

# 24. Open Questions for the Team

1. Should rankings be global, category-based, group-based, or all three?
2. Should casual games affect ranking by default?
3. Should players be allowed to opt out of ranked games?
4. Should score confirmation require all players, majority vote, or only host approval?
5. Should coordinators have special verification powers?
6. Should groups be public by default or private by default?
7. Should player profiles be discoverable by default?
8. Should ranking consider margin of victory?
9. Should beach, indoor, and grass volleyball have separate rankings?
10. Should gender balancing be part of MVP team generation?
11. Should hosts be rated or trusted over time?
12. Should players be able to manually add non-app players to a game?
13. Should a result affect rankings if not all players use the app?
14. Should the app support multiple matches inside one hosted game?
15. Should recurring scheduling be MVP or phase two?

---

# 25. Proposed MVP Definition

The MVP should prove three main assumptions:

1. Players want a profile and ranking.
2. Hosts want easier team sorting.
3. Groups want easier scheduling.

The MVP should focus on this loop:

1. Player creates profile.
2. Host creates game.
3. Players join.
4. Host generates teams.
5. Game is played.
6. Host enters result.
7. Result is finalized.
8. Rankings update.
9. Players return to check ranking and upcoming games.

If this loop is useful, the app has a strong foundation for networking, scheduling, leagues, and tournaments.

---

# 26. Final Recommendation

Build the app as a modular monolith first.

Do not start with microservices.

A modular monolith using React, .NET 10, ASP.NET Core Identity, EF Core, and Supabase Postgres will be easier to build, debug, deploy, and iterate.

The most important early design decision is to keep the ranking system, game result workflow, and authorization rules cleanly separated from the UI. These are the core business rules and should be designed carefully from the beginning.

The first production-ready version should prioritize:

* Trustworthy ranking
* Easy game creation
* Easy player invites
* Good team balancing
* Simple scheduling
* Strong privacy controls
* Clear result confirmation

This gives the app a practical use case immediately while leaving room for larger social, league, and scheduling features later.
