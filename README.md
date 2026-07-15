# Roster Up

Full-stack volleyball networking app foundation.

## Stack

- Frontend: React, TypeScript, Vite, Tailwind CSS, shadcn/ui structure.
- Backend: ASP.NET Core Web API, clean architecture projects.
- Database: PostgreSQL on Supabase.
- ORM: EF Core with Npgsql.
- Auth: ASP.NET Core Identity API foundation.

## Repository Structure

- `frontend`: React app.
- `backend`: .NET solution and projects.
- `docs`: high-level product and architecture notes.

## Backend

This machine currently has .NET SDK `9.0.311`, so the backend targets `net9.0` for local build verification. When the .NET 10 SDK is installed, update project target frameworks to `net10.0` and move package versions to the matching .NET 10 line.

Configure a local connection string in `backend/VolleyballApp.Api/appsettings.Development.json` or through user secrets. Do not commit real Supabase credentials.

```powershell
cd backend
dotnet restore
dotnet build
dotnet run --project .\VolleyballApp.Api\VolleyballApp.Api.csproj
```

Health check:

```powershell
Invoke-RestMethod https://localhost:7215/health
```

Auth sessions use ASP.NET Core Identity application cookies. The current local
default is an 8-hour sliding session; expired or forbidden API requests return
`401` or `403` instead of redirecting to an HTML login page. The frontend treats
those responses as session expiry, clears cached server state, and returns to
the sign-in screen.

Development runs seed a few local test accounts when
`DevelopmentSeed:Enabled` is `true` in
`backend/VolleyballApp.Api/appsettings.Development.json`. These are real
Identity users with player profiles and should only be used against a local/dev
database:

```text
test1@rosterup.local / Pass123!
test2@rosterup.local / Pass123!
test3@rosterup.local / Pass123!
test4@rosterup.local / Pass123!
```

Set a local database connection string with user secrets:

```powershell
dotnet user-secrets set --project backend/VolleyballApp.Api "ConnectionStrings:DefaultConnection" "Host=YOUR_SUPABASE_HOST;Port=5432;Database=postgres;Username=postgres;Password=YOUR_PASSWORD;SSL Mode=Require;Trust Server Certificate=true"
```

Run EF Core migrations:

```powershell
dotnet tool restore
dotnet dotnet-ef database update --project backend/VolleyballApp.Infrastructure --startup-project backend/VolleyballApp.Api
```

## Frontend

Create `frontend/.env` if the API is not running on the default URL:

```powershell
VITE_API_BASE_URL=https://localhost:7215
```

```powershell
cd frontend
npm install
npm run dev
```

Build:

```powershell
npm run build
```

## Configuration

Use `backend/VolleyballApp.Api/appsettings.example.json` as the shape for PostgreSQL configuration. Replace placeholders locally only.
