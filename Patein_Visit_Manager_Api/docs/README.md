# Patient Visit Manager - .NET Web API

Author: Noman Nawaz Cheema  
Date: 2025-08-16

## Setup
1. appsettings.json
   - ConnectionStrings.DefaultConnection: set to your SQL Server
   - Jwt: set a strong Key, Issuer, Audience
2. Run the API (Visual Studio / `dotnet run`).
   - On first run, the app creates DB/tables and seeds fees + admin user.
3. Login
   - POST `/api/auth/login` with `{ "username": "admin", "password": "Admin@123" }`
   - Use the returned token for Bearer auth in subsequent calls
4. UI
   - `/login.html`, `/index.html` (Patients), `/doctors.html`, `/visits.html`

## Endpoints
- Auth: `POST /api/auth/register`, `POST /api/auth/login`
- Patients: CRUD (secured)
- Doctors: CRUD (secured, Admin for write)
- Visits: CRUD + search + weekly summary + type counts (secured)
- Fees: list and by-type (secured)
- Activity: list (Admin)

## Data Access
- ADO.NET via `ISqlConnectionFactory` and repositories
- Repositories: Patient, Doctor, Visit, Fee, Activity, Auth

## DI & Patterns
- Repository Pattern for persistence
- Services (`AuthService`) for logic
- Dependency Injection configured in `Program.cs`
- JWT Authentication with role-based authorization

## SQL
- `docs/sql/create_tables.sql`: schema
- `docs/sql/seed_data.sql`: fees + admin

## Postman
- Create a collection with:
  - Auth: login
  - Patients/Doctors/Visits/Fees/Activity calls with Bearer token
