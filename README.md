# GamePlanetarium

Interactive space quiz application created for Dnipro Planetarium (Planetarium Noosphere), rebuilt on .NET 7 with a WPF desktop game client, an ASP.NET Core MVC admin panel, and SQL Server persistence.

## Solution Structure

- `src/GamePlanetarium.Domain` — core quiz domain model, 15 localized Ukrainian/English question and image seeds, EF Core `GameDb` context and seeder, AutoMapper profiles, and game statistics collection.
- `src/GamePlanetarium` — fullscreen WPF kiosk application (`net7.0-windows`) with Ukrainian/English localization toggle, single-instance guard, progress-indicated reset/localization switching, and automatic offline fallback when SQL Server is unavailable.
- `src/GamePlanetarium.WebUI` — ASP.NET Core MVC web interface for viewing and editing localized questions, answers, and PNG images, as well as inspecting and deleting game session statistics.
- `tests/GamePlanetarium.Domain.UnitTests` — xUnit test suite covering domain logic, seeds, mappings, and statistics collection.

## Prerequisites

- Windows (required for the WPF client)
- .NET 7 SDK
- SQL Server LocalDB (optional for running the WPF client; required for `GamePlanetarium.WebUI` and statistics persistence)

## Configuration

Both `src/GamePlanetarium/appsettings.json` and `src/GamePlanetarium.WebUI/appsettings.json` use LocalDB by default:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=GamePlanetarium;Trusted_Connection=True;"
  }
}
```

On first launch of the WPF application with an available SQL Server instance, `GameDbSeeder` automatically creates the `GamePlanetarium` database and seeds all 15 Ukrainian and English questions along with their images. If SQL Server is unreachable, the WPF application falls back to its built-in seeds and runs without saving statistics.

## Build and Test

```bash
dotnet build GamePlanetarium.sln
dotnet test tests/GamePlanetarium.Domain.UnitTests/GamePlanetarium.Domain.UnitTests.csproj
```

To run either application:

```bash
dotnet run --project src/GamePlanetarium/GamePlanetarium.csproj
dotnet run --project src/GamePlanetarium.WebUI/GamePlanetarium.WebUI.csproj
```
