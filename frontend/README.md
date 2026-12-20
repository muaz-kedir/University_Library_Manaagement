# ULMS Frontend (`View` Layer — Placeholder)

This directory is reserved for the **React SPA (Vite + React Router + Axios)** representing the **View** layer in the University Library Management System's MVC-style layered architecture.

## Planned Structure
```text
frontend/
  src/
    components/   # Shared design-system components (#174A38, status pills, tables, steppers)
    pages/        # Public Catalog & Staff Workspace screens (24 Figma flows)
    services/     # Axios HTTP client calling Library.Api endpoints with JWT header
    hooks/        # Reusable state/data hooks
    contexts/     # Auth/role context (no passwords or direct DB access)
```

> **Note**: The React application will be implemented in its dedicated frontend phase. Do not create Razor Views or connect directly to PostgreSQL from the frontend.
