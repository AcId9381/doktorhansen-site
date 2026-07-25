# QuickStart — Swagger DevelopmentOnly Filter

A minimal sample showing how to:
- Hide `[DevelopmentOnly]` endpoints from Swagger/OpenAPI outside Development
- Split endpoints into multiple Swagger docs using `ApiExplorer.GroupName`

## Run

```bash
dotnet run
```

Open Swagger UI:
- Development: http://localhost:5000/swagger (shows **v1** and **Test**)
- Production: only **v1** docs; Development-only endpoints are hidden

## Wiring

- `Program.cs` configures Swagger and calls:
  ```csharp
  c.ExcludeDevelopmentOnlyAndGroupByApiExplorerGroup(builder.Environment, defaultGroup: "v1");
  ```
- `Controllers/TestController.cs` has a public endpoint (`v1`) and a dev-only endpoint (`Test`).

## Bring in WebInfra

Choose **one**:

- **Project reference**: point to your local `DoktorHansen.WebInfra.csproj` (uncomment in the `.csproj`).
- **NuGet**: if you pack & publish the library, add a `PackageReference` to the published version.
