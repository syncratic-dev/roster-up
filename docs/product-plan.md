# Product Plan

## Goal

Roster Up helps volleyball players find games, organize recurring groups, balance teams, record results, and track rankings.

## Initial Scope

- Player profiles with basic skill and position information.
- Game hosting and joining.
- Balanced team generation from rankings.
- Game result entry and ranking updates.
- Groups for recurring communities.
- Scheduled events and availability polls.

## Implemented Product Slices

### Auth

- Email/password registration and login through ASP.NET Core Identity.
- Cookie-based authenticated API access from the React frontend.
- Logout and current-user session check.

### Player Profiles

- Authenticated users can create and update a basic player profile.
- Current profile fields are display name, location, and bio.

### Games

- Users with a profile can host games with title, location, scheduled start, notes, max players, and visibility.
- Public open games are browsable.
- Users can join public games from the open games list.
- Users can join public or unlisted games by join code.
- Users can view their hosted games and games they joined.
- Non-host participants can leave joined games before play starts.
- Hosts can remove joined participants or mark them as no-show.
- Hosts manage game lifecycle: lock, unlock, start, complete, and cancel.
- Completed games require a final score with one winner and one loser.

## Current Game Rules

- Open games can be joined if they are not full.
- Locked games cannot be joined, but hosts can unlock them with confirmation.
- In-progress games cannot be joined or left.
- Completed games show final scores and are read-only for now.
- Cancelled games are inactive.
- Hosts cannot leave their own games; they cancel instead.
- Participant history is preserved with statuses: joined, left, removed, and no-show.

## Out of Scope For The Foundation

- Payments.
- Messaging.
- Tournament management.
- Native mobile apps.

## Out of Scope For Current Game Slices

- Team generation.
- Ranking updates from results.
- Result confirmation or disputes.
- Group invitations and private-game invite management.
