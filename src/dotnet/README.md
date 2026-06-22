# .NET migration source tree

This directory contains the ASP.NET Core migration proof-of-concept.

## Project

- `EyfReform.Web`: MVC web app with route and endpoint parity for key Rails flows.

## Run

```bash
cd src/dotnet/EyfReform.Web
/usr/local/share/dotnet/dotnet run
```

## Docker

Production-style container:

```bash
docker compose -f docker-compose.dotnet.yml up --build
```

Development with file watching:

```bash
docker compose -f docker-compose.dotnet.dev.yml up --build
```

Test target:

```bash
docker compose -f docker-compose.dotnet.test.yml run --rm app
```

From the repository root, helper scripts are also available:

```bash
bin/docker-dotnet
bin/docker-dotnet-dev
bin/docker-dotnet-test
```

Run integration tests directly:

```bash
cd src/dotnet
/usr/local/share/dotnet/dotnet test EyfReform.Web.Tests/EyfReform.Web.Tests.csproj
```

GitHub Actions workflow:

- .github/workflows/dotnet-test.yml

The test project includes integration assertions for:

- health and error routes
- webhook endpoint responses
- cookie banner visibility based on consent cookie
- analytics script gating by consent
- CMS-driven header/footer link rendering

## Notes

- Content is fetched from Contentful when `Cms` settings are configured.
- If credentials are missing, the app uses placeholder content so routes still function.
- Rails source remains separate and untouched.
- Redirect parity includes:
	- YAML redirects loaded from `config/redirects/301_redirects.yml`
	- legacy explicit redirect for the historic `send-meeting-the-needs-of-all-children` path
- Dynamic page routes reject malformed dot-segments to mirror Rails route constraints.
- `/resources/:id` is available in preview/test mode and returns 404 in non-preview production mode.
