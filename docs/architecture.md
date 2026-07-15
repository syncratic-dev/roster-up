# Architecture

## Shape

The backend starts as a modular monolith using clean architecture boundaries:

- `VolleyballApp.Domain`: domain entities and business rules.
- `VolleyballApp.Application`: use cases, interfaces, and application services.
- `VolleyballApp.Infrastructure`: EF Core, PostgreSQL, Identity, and external services.
- `VolleyballApp.Api`: HTTP API composition and endpoints.
- `VolleyballApp.Tests`: automated tests.

## Dependency Direction

`Domain` has no project dependencies. `Application` depends on `Domain`. `Infrastructure` depends on `Application` and `Domain`. `Api` depends on `Application` and `Infrastructure`.

## Frontend

The frontend is a Vite React TypeScript app with Tailwind CSS and shadcn/ui-compatible aliases and component structure.

## Current Backend Implementation Notes

- HTTP endpoints are composed in `VolleyballApp.Api/Program.cs` using ASP.NET Core minimal APIs.
- Auth is backed by ASP.NET Core Identity and cookie authentication.
- JSON enum values are serialized and deserialized as strings at the API boundary.
- Application services own use-case orchestration and persistence abstractions.
- Domain entities own business rules such as game lifecycle transitions, join eligibility, leave rules, and score validation.
- EF Core configurations live in `VolleyballApp.Infrastructure/Persistence/Configurations`.
- EF migrations live in `VolleyballApp.Infrastructure/Persistence/Migrations`.

## Current Frontend Implementation Notes

- API functions and shared response/request types live in `frontend/src/lib/api.ts`.
- The games workflow currently lives in `frontend/src/pages/GamesPage.tsx`.
- Game data is loaded and mutated with TanStack Query.
- Forms use React Hook Form with Zod validation.
- The Games page currently has tabs for creating games, browsing open games, hosted games, and joined games.

## Architecture Review Topics

- Whether `Program.cs` should stay as the endpoint composition point or move to route modules as API area count grows.
- Whether the current game application service should be split into narrower command/query handlers.
- Whether query DTO projection should move closer to EF queries to avoid loading aggregate graphs for list views.
- Whether optimistic concurrency should be added for joins, leaves, lifecycle actions, and completion.
- Whether frontend game page state should be split into smaller components or route-level pages.
