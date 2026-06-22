# Rails to .NET migration proof-of-concept

This repository now includes a parallel ASP.NET Core MVC implementation under `src/dotnet` while preserving the Rails app.

## What has been migrated

- Route parity for:
  - `/`
  - `/health`
  - `/404`, `/422`, `/500`, `/503`
  - `/:section`, `/:section/:slug`, `/:section/:overview/:slug`
  - `/resources/:id` (preview/test equivalent behavior)
  - `/change`, `/release` webhooks
  - `/settings` stub endpoint
  - explicit legacy redirect for `/get-help-to-improve-your-practice/send-meeting-the-needs-of-all-children`
  - YAML-driven 301 redirect map from `config/redirects/301_redirects.yml`
  - dynamic page segment hardening to reject malformed dot segments (mirroring Rails section/slug constraints)
  - preview/test-only behavior for `/resources/:id`
- Content service abstraction with Contentful Delivery/Preview API support.
- Contentful linked-entry and asset mapping for child cards, nested resources, and footer imagery.
- Cache invalidation hooks for webhook-triggered content updates.
- Markdown rendering for CMS fields.
- Razor view composition for:
  - hero pages
  - card page grids
  - side-navigation style pages
  - CTA blocks
  - other resources blocks
  - citation, print, and back-to-top sections
- Layout chrome parity slice for:
  - cookie banner and preference persistence
  - analytics script injection gated by cookie consent
  - CMS-driven header navigation and footer links
- Dockerized .NET runtime with dedicated compose files for production, development, and test targets.
- Integration test project with route and cookie flow checks.
- Dedicated .NET GitHub Actions pipeline for build/test.
- HTML integration assertions for cookie banner visibility, analytics consent gating, and CMS-driven header/footer links.
- CI smoke-run step validating live endpoint behavior after build/test.

## What is intentionally incomplete

- Full GOV.UK component parity and exact visual parity.
- Complete Contentful graph hydration across all custom content types and deeply nested relationships.
- Authentication/session/cookie behavior parity.
- Full test suite parity with Rails specs.
- CI/CD workflow parity with existing Rails deployment pipelines.
- Full visual parity for all GOV.UK components and typography.

## Separation of sources

- Rails: repository root (existing application).
- .NET: `src/dotnet/EyfReform.Web`.

## Next migration steps

1. Add broader integration coverage for page templates and CMS edge-cases.
2. Port remaining GOV.UK component behaviors and accessibility semantics.
3. Add side-by-side environment deployment and smoke checks in CI/CD.
4. Introduce a cutover strategy for route-by-route migration from Rails to .NET.
