# Navigation & the page registry

How the site's header navigation menu decides which links to show, and where to
declare a new page.

> Read this before adding a page to the menu, changing an access tier, or
> touching `NavMenuViewComponent`, the `Navigation/` folder, or the nav markup in
> `_Layout.cshtml`.

---

## The idea

A central **page registry** is the single source of truth for the site's
navigable pages. Each page is declared **once** with a title, a route, the
access level required to reach it, and a display order. A
`NavMenuViewComponent` filters that registry against the current
`ClaimsPrincipal` and renders the menu in the `_Layout` header, so a visitor is
never shown a link that would just bounce them to login or a `403`.

Hiding a link is **UX only**. The `[Authorize]` attributes on the controllers
remain the real security boundary; the registry's access levels *mirror* those
attributes but do not enforce them.

---

## The pieces

All types live in
[`DoktorHansen.Site/Navigation`](../DoktorHansen.Site/Navigation):

| Type | Role |
|------|------|
| `AccessLevel` | The tier a page requires: `Public`, `Authenticated`, or `Admin`. |
| `NavPage` | A page descriptor: title, route, access level, order. |
| `IPageRegistry` / `PageRegistry` | The declared pages (single source of truth). |
| `INavigationService` / `NavigationService` | Filters the registry against a principal and orders the result. |
| `NavMenuItem` | A rendered link: title, route, and whether it's the current page. |
| `NavMenuViewComponent` | Builds the visible menu and marks the active link. |

The view lives at
[`Views/Shared/Components/NavMenu/Default.cshtml`](../DoktorHansen.Site/Views/Shared/Components/NavMenu/Default.cshtml)
and is rendered in the header via `<vc:nav-menu/>` in `_Layout.cshtml`. Both the
registry and the service are stateless singletons, registered in
[`ServiceCollectionExtensions`](../DoktorHansen.Site/DependencyInjection/ServiceCollectionExtensions.cs).

---

## Visibility rules

`NavigationService` keeps a page only when the principal satisfies its
`AccessLevel`:

| Access level | Shown when | Mirrors |
|--------------|-----------|---------|
| `Public` | always | (no attribute) |
| `Authenticated` | `User.Identity.IsAuthenticated` | `[Authorize]` |
| `Admin` | `User.IsInRole(AppRoles.Admin)` | `[Authorize(Policy = "Admin")]` |

So a signed-out visitor sees only `Public` links; an authenticated non-admin
also sees `Authenticated` links; an admin sees everything. The admin role name
comes from [`AppRoles`](../DoktorHansen.Site/Authentication/AppRoles.cs), shared
with the `Admin` policy so the two never drift.

The current page is highlighted: `NavMenuViewComponent` compares the request
path to each route (root `/` matches only itself; other routes also match nested
paths such as `/profile/settings`).

---

## Adding a page to the menu

1. Add a `new NavPage(...)` to `PageRegistry.Pages` with the correct
   `AccessLevel` and an `Order` value.
2. Make sure the controller/action behind the route carries the matching
   `[Authorize]` attribute — the registry entry must mirror it, and the
   attribute is what actually enforces access.
3. That's it: the menu picks the page up automatically. Add a visibility test
   in `NavigationServiceTests` if the tier is new.

---

## Tests

- `Navigation/NavigationServiceTests` — filtering for anonymous / authenticated
  non-admin / admin, and ordering.
- `Navigation/NavMenuViewComponentTests` — the header renders the right links
  per tier end-to-end, and highlights the active page.
