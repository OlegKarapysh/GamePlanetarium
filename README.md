# GamePlanetarium

Interactive space quiz application created for Dnipro Planetarium (Planetarium Noosphere), rebuilt on .NET 7 with a WPF desktop game client, an ASP.NET Core MVC admin panel, and SQL Server persistence.

## Solution Structure

- `src/GamePlanetarium.Domain` — core quiz domain model, normalized multilingual question/answer translation entities with shared images, 15 Ukrainian/English question and image seeds, EF Core `GameDb` context, seeder and loader, AutoMapper profiles, and language-aware game statistics collection.
- `src/GamePlanetarium` — fullscreen WPF kiosk application (`net7.0-windows`) with `.resx`-based `LocalizationService`, synchronous multi-language switching, single-instance guard, and automatic offline fallback when SQL Server is unavailable.
- `src/GamePlanetarium.WebUI` — ASP.NET Core MVC web interface with parameterized language views, side-by-side translation editing with shared answer correctness and optional PNG uploads, and game session statistics inspection.
- `tests/GamePlanetarium.Domain.UnitTests` — xUnit test suite covering domain logic, seeds, multilingual mappings, deduplicated seeding/loading, and statistics collection.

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

On first launch of the WPF application with an available SQL Server instance, `GameDbSeeder` automatically creates the `GamePlanetarium` database and seeds all 15 questions with their Ukrainian and English translations and deduplicated images. If SQL Server is unreachable, the WPF application falls back to its built-in seeds and runs without saving statistics.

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
