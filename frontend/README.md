# ULMS Frontend (`React + TypeScript + Vite`)

Staff-facing frontend for the **Haramaya University Library Management System (ULMS)**.

## Technology Stack

- **React 18** + **TypeScript 5** (strict mode)
- **Vite 6** (dev server on port `5173`, matching backend CORS `http://localhost:5173`)
- **React Router 6** (protected & role-based route guards)
- **Axios** (centralized API client with Bearer token injection & RFC 7807 error normalization)
- **Vitest + React Testing Library + jsdom**

No third-party UI component library is introduced; styling uses the Haramaya ULMS Figma design tokens (`#174A38`, `#E4EFE9`, `#F4F6F4`, `#A67828`, `#F7EEDD`) in `src/styles/tokens.css`.

## Architecture

```text
frontend/
  src/
    api/          # Axios client, base URL resolver, RFC 7807 error normalization, 401 hook
    components/   # LoadingScreen and shared UI primitives
    contexts/     # AuthContext (session bootstrap, login, logout, expiry timer)
    hooks/        # useAuth()
    layouts/      # AppLayout (responsive #174A38 sidebar, top bar, role-aware nav)
    pages/        # LoginPage, DashboardPage, ForbiddenPage, NotFoundPage
      features/   # Catalog/copies, staff, settings, members, circulation, reservations, resolutions, reports
    routes/       # ProtectedRoute (auth + role guards)
    services/     # authService (POST /auth/login, GET /auth/me)
    styles/       # Design tokens and responsive layout styles
    test/         # Vitest setup + unit/component tests
    types/        # TypeScript mirrors of backend DTOs & ApiError
    utils/        # sessionStorage helpers & role-aware navigation definitions
```

## Setup & Commands

```bash
cd frontend
cp .env.example .env
npm install
```

| Command | Purpose |
|---|---|
| `npm run dev` | Start Vite dev server at `http://localhost:5173` (proxies `/api` to `http://localhost:5080`) |
| `npm run build` | Type-check (`tsc -b`) and produce production build in `dist/` |
| `npm run typecheck` | Run strict TypeScript check without emitting files |
| `npm test` | Run Vitest suite once |
| `npm run preview` | Preview the production build locally |

## Environment Configuration

See `.env.example`:

- `VITE_API_BASE_URL` — API base URL without trailing slash.
  - Default: `/api/v1` (uses the Vite dev proxy targeting `http://localhost:5080`).
  - Direct cross-origin option in dev: `http://localhost:5080/api/v1` (allowed by backend `Cors:AllowedOrigins`).
  - In production, configure the reverse proxy to serve the SPA and route `/api/*` to the ASP.NET Core API over HTTPS.

Never commit `.env` files, tokens, or credentials.

## Backend Authentication Integration

Integrated strictly with existing `AuthController` endpoints:

- **`POST /api/v1/auth/login`** (`AllowAnonymous`) — returns `accessToken`, `tokenType`, `expiresAtUtc`, and safe `staff` profile (`role`: `'Manager' | 'Assistant'`).
- **`GET /api/v1/auth/me`** (`StaffOnly`) — validates the stored token against the database on app boot and returns the authoritative `StaffResponseDto`. Deactivated or demoted tokens are immediately rejected with `401`.
- **Logout limitation:** The backend uses stateless JWT Bearer authentication and does **not** expose a `POST /api/v1/auth/logout` endpoint. Logout clears the client session immediately and redirects to `/login`.
- **No refresh token endpoint:** When `expiresAtUtc` is reached (or any protected request returns `401`), the session is cleared and the user is redirected to `/login` with a session-expired notice.

## Token Storage Security Note

The JWT session (`accessToken` + `expiresAtUtc`) is held in React state and persisted in **`sessionStorage`** (tab-scoped, cleared when the tab closes) rather than `localStorage` so sessions survive tab reloads while limiting persistence exposure.

**Important:** Neither `sessionStorage` nor `localStorage` protects against XSS attacks. Tokens and passwords are never logged, and server-side JWT validation + role policies remain the authoritative security boundary. Stronger cookie-based (`HttpOnly; Secure; SameSite=Strict`) sessions would require an approved backend change outside Prompt 15.

## Role-Based Navigation & Routes

| Role | Navigation Sections | Access |
|---|---|---|
| **Library Assistant** (`Assistant`) | Dashboard, Catalog & Copies, Members, Circulation, Reservations | Operations routes only; `/admin/*` redirects to `/forbidden` (`403`) |
| **Library Manager** (`Manager`) | All Operations + Damaged & Lost, Reports & Statistics, Settings & Lookups, Staff Accounts | Full Operations + Administration access |

> Login, Loading, Unauthorized/Forbidden (`403`), Not Found (`404`), Dashboard, and role-aware module routes use the existing authentication and navigation shell.

## Resource Catalog and Physical Copies

The Task 19/20 staff workspace uses the existing `/api/v1/resources`, `/api/v1/authors`, and `/api/v1/copies` APIs. Resource and author writes, author associations, copy registration, and copy metadata updates are available to both `Assistant` and `Manager`. Resource archival is `StaffOnly`; permanent resource deletion is shown only to `Manager` and remains enforced by the API. Copy status is intentionally read-only here because the backend changes it through circulation or Manager resolution workflows.

The anonymous `/public-catalog` route uses the existing public catalog search and detail endpoints. Those endpoints accept resource-type and subject-category IDs but do not expose public lookup options; the page documents this limitation and provides optional ID filters rather than inventing public lookup data. Binary cover upload is also not exposed by the current API; staff can only submit the schema-backed `CoverImagePath` value. No mock catalog data is used.

## Staff Operations and Administration

The staff workspace also integrates the existing `/api/v1` APIs for staff accounts, settings/lookups, members/status history, loans/renewals/returns/overdue items, reservations, and Manager copy resolutions. Manager-only pages remain nested under the existing route guard; the backend remains authoritative for eligibility, FIFO, overdue, and copy-state rules. See the page service files under `src/features/*` for the endpoints consumed.

Detailed oversight report endpoints are not present in the current backend. Reports & Statistics therefore displays only live counts returned by the existing dashboard APIs and explicitly identifies detailed reports/date ranges/exports as a backend dependency; it does not fabricate report data.
