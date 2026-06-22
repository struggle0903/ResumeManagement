# Resume Management System

MVP implementation based on `PRD.md`.

- Backend: .NET 10 + ASP.NET Core Web API + EF Core + SQLite
- Frontend: React + Ant Design + Vite
- Features: login, RBAC, users/roles/permissions, resume management, avatar upload, project images, share links, access logs, operation logs, PDF export

## Default Admin

- Username: `???`
- Password: `andy@930!.`

Change the password and `Jwt:Key` before production deployment.

## Start Backend

```powershell
dotnet run --project src/ResumeManagement.Api/ResumeManagement.Api.csproj --launch-profile http
```

Backend URL:

```text
http://localhost:9000
```

Swagger UI:

```text
http://localhost:9000/swagger
```

The first run creates `resume-management.db` and seeds the default admin, role, and permissions.

## Start Frontend

```powershell
cd web
npm install
npm run dev
```

Vite proxies `/api` to `http://localhost:9000`.

## Build

```powershell
dotnet build ResumeManagement.slnx
cd web
npm run build
```

## Notes

SQLite is used for local development. To switch to MySQL or PostgreSQL, replace the EF Core provider and `ConnectionStrings:DefaultConnection`.
