# Klassologi

Klassologi är en social plattform för klasser: anslagstavlor med inlägg,
kommentarer och reaktioner, klassmedlemskap med roller och inbjudningar.
Detaljer finns i [Specifications/](Specifications/).

## Krav

- .NET 10 SDK
- Node.js 20 eller nyare
- MySQL 8 (lokal instans på port 3306)

## Databasen

Skapa databas och användare (utvecklingsvärden – samma som i
`src/Klassologi.Api/appsettings.json`):

```sql
CREATE DATABASE klassologi CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE USER 'klassologi'@'localhost' IDENTIFIED BY '';
GRANT ALL PRIVILEGES ON klassologi.* TO 'klassologi'@'localhost';
```

Schemat migreras automatiskt vid API:start från versionerade SQL-skript i
`src/Klassologi.Api/Data/Migrations/Sql`.

## Kör i utveckling

1. Starta API:t (port 5286, `ASPNETCORE_ENVIRONMENT=Development`):

   ```sh
   dotnet run --project src/Klassologi.Api
   ```

2. Starta webbappen (port 5173, proxyar `/api` till 5286):

   ```sh
   cd src/web
   npm install
   npm run dev
   ```

3. Öppna http://localhost:5173 och logga in via utvecklingsinloggningen
   (e-postadress + visningsnamn). Utvecklingsinloggningen
   (`/api/dev/login`) är en tillfällig lösning och aktiveras bara i
   utvecklingsmiljön – se Q2 i `Specifications/Questions.md`.

## Tester

- Backend (xUnit): `dotnet test`
- Frontend (TypeScript-kompilering + bygge): `cd src/web && npm run build`

## Struktur

```
src/
  Klassologi.Api/        ASP.NET Core Minimal API, Dapper + MySqlConnector
    Auth/                Inloggningsidentitet (claims)
    Data/                Anslutning + versionerade migreringsskript
    Features/            Endpoints organiserade per funktion (Classes, Posts, Identity)
  web/                   TypeScript + Vite + lit-html
tests/
  Klassologi.Api.Tests/  xUnit-enhetstester
Specifications/          Krav, use cases, tekniska beslut och öppna frågor
```