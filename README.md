# FarmeORT

FarmeORT is a web application for organizing knockout tournaments of turn-based Aura battles. Players build a skill repertoire and enter tournaments, organizers run each round, and battle results update the Elo ranking.

Team project for **Application Design II** at **Universidad ORT Uruguay** (2026).

## Features

- Public tournament and ranking pages, with separate roles for players, organizers, and administrators.
- Player skill repertoires and tournament enrollment with eligibility and skill requirements.
- Elimination rounds, turn-based skill use, and battle resolution when play ends or a player forfeits.
- Configurable Elo rules and tournament states, including suspension.
- JSON and XML skill imports through plugins loaded at runtime.
- Audit records for changes to skills and tournaments.

## Architecture

| Component | Responsibility |
|---|---|
| `Frontend/` | Angular 21 application written in TypeScript |
| `src/WebApi/` | ASP.NET Core REST API on .NET 10 with JWT authentication |
| `src/Domain/` and `src/BusinessLogic/` | Tournament and battle rules, enrollment, and Elo calculations |
| `src/DataAccess/` | SQL Server persistence and migrations via Entity Framework Core |
| `src/Plugins/` | Plugin contract, runtime loader, and JSON and XML importers |

## Run locally

Use the **.NET 10 SDK**, **Node.js 24**, and a **SQL Server** instance. Follow the [API and database setup guide](Datos/Instalacion.md) to initialize the database and configure the API. Start the API from the repository root.

```bash
dotnet run --project src/WebApi --launch-profile http
```

Start the Angular development server from a second terminal at the repository root.

```bash
cd Frontend
npm ci
npm start
```

The local frontend runs at `http://localhost:4200` and connects to the API at `http://localhost:5076`. See the [frontend setup guide](Datos/GuiaInstalacionFrontend.md) for configuration details.

## Tests

Run the .NET test suite from the repository root.

```bash
dotnet test FarmeOrt.sln
```

The repository also includes a [Postman collection](Datos/FarmeOrt.postman_collection.json) for exploring the API.

## Documentation

The technical report for version `v2.0.0` covers the logical architecture, interaction diagrams, persistence, Angular frontend, and the design decisions behind Elo rules and plugin-based imports. The PDF can be published alongside the project release on the [Releases](https://github.com/juamperuizf/FarmeORT/releases) page.

## Team

- Shaiel Tito Virgilio
- Juan Pedro Ruiz ([juamperuizf](https://github.com/juamperuizf))
- Bruno Rosa
