# SafeVault

Docs note: This file is synchronized with the root README.

SafeVault is a .NET 10 ASP.NET Core minimal API backend application.

## What the project contains

SafeVault backend includes:

- HTTP endpoints under `/api` for submissions, users, auth, and role management.
- MySQL persistence using parameterized queries.
- Input validation that rejects suspicious SQL/XSS-like payloads.
- Password hashing and verification using PBKDF2 with per-password salt.
- NUnit tests that cover validation and password hashing behavior.

## Main structure

- Entry point and startup wiring: [Program.cs](Program.cs)
- Endpoint mappings: [Endpoints/UserEndpoints.cs](Endpoints/UserEndpoints.cs)
- Repository contract: [Data/ISafeVaultRepository.cs](Data/ISafeVaultRepository.cs)
- MySQL repository implementation: [Data/SafeVaultRepository.cs](Data/SafeVaultRepository.cs)
- Input validation: [Security/InputValidator.cs](Security/InputValidator.cs)
- Password hashing: [Security/PasswordHasher.cs](Security/PasswordHasher.cs)
- Test suite: [Tests/TestInputValidation.cs](Tests/TestInputValidation.cs)

## Runtime behavior

On startup, the backend app:

1. Reads ConnectionStrings:SafeVaultDb from appsettings.
2. Registers the repository in dependency injection.
3. Ensures database schema exists and adds PasswordHash column if missing.
4. Migrates legacy submissions records into Users when applicable.
5. Enables CORS and maps all endpoints under `/api`.

## API endpoints

- POST /api/submissions: accepts form-urlencoded or JSON user submission.
- GET /api/users: returns saved users ordered by newest first.
- GET /api/users/search?q=<term>: search by username or email.
- PUT /api/users/{username}/role: admin-only role assignment.
- POST /api/auth/register: validates credentials, hashes password, stores user.
- POST /api/auth/login: validates credentials and verifies hashed password.

## Quick start

```powershell
cd "C:\Users\Admin\Desktop\.NET Development\Security&Authentication\SafeVaultProject\SafeVault-backend"
dotnet restore
dotnet run --urls http://127.0.0.1:5001
```

Frontend is now separated in the root [SafeVault-frontend](../SafeVault-frontend) folder.

## How to test

### 1. Run automated tests

From the project directory:

```powershell
cd "C:\Users\Admin\Desktop\.NET Development\Security&Authentication\SafeVaultProject"
dotnet test .\SafeVault-backend\SafeVault.csproj
```

Current local verification in this workspace:

- Total tests: 19
- Failed: 0
- Succeeded: 19

### 2. Manual testing in browser

1. Start the backend app:

```powershell
dotnet run --urls http://127.0.0.1:5001
```

2. Start frontend static server from `../SafeVault-frontend`.
3. Open `http://127.0.0.1:5500/`.
4. Verify frontend can call backend APIs.

### 3. Manual API testing

Use Postman, VS Code REST client, curl, or PowerShell.

Choose one API base URL (depending on how you run the app):

- http://127.0.0.1:5001/api
- http://localhost:5139/api

#### Endpoint security requirements

- No auth required:
  - POST /api/submissions
  - POST /api/auth/register
  - POST /api/auth/login
- Basic auth required (admin role):
  - GET /api/users
  - GET /api/users/search
  - PUT /api/users/{username}/role

Registration security behavior:

- A user can register with role user.
- Role admin can only be self-registered when there are currently zero admin accounts in the system (bootstrap only).
- After bootstrap, admin role changes must use PUT /api/users/{username}/role with admin Basic auth.

#### Recommended test order

1. Register an admin user.
2. Register a normal user.
3. Login with each user to verify credentials.
4. Call protected endpoints using admin Basic auth.
5. Verify protected endpoint denies non-admin users.

#### Postman setup for protected endpoints

For GET /api/users, GET /api/users/search, and PUT /api/users/{username}/role:

1. Open Authorization tab.
2. Set Type to Basic Auth.
3. Enter admin username and password.
4. Send request.

Expected responses:

- 200 OK: valid admin credentials.
- 401 Unauthorized: missing or invalid credentials.
- 403 Forbidden: valid credentials but non-admin role.

#### Request examples

- Register admin

Note: the admin registration example is intended for initial bootstrap only.

```http
POST http://127.0.0.1:5001/api/auth/register
Content-Type: application/json

{
  "username": "admin1",
  "email": "admin1@example.com",
  "password": "StrongPass123!",
  "role": "admin"
}
```

- Register normal user

```http
POST http://127.0.0.1:5001/api/auth/register
Content-Type: application/json

{
  "username": "secure_user",
  "email": "secure.user@example.com",
  "password": "StrongPass123!",
  "role": "user"
}
```

- Login

```http
POST http://127.0.0.1:5001/api/auth/login
Content-Type: application/json

{
  "username": "admin1",
  "password": "StrongPass123!"
}
```

- Submit user record

```http
POST http://127.0.0.1:5001/api/submissions
Content-Type: application/json

{
  "username": "demo_user",
  "email": "demo.user@example.com"
}
```

- List users (requires admin Basic auth)

```http
GET http://127.0.0.1:5001/api/users
Authorization: Basic <base64(admin1:StrongPass123!)>
```

- Search users (requires admin Basic auth)

```http
GET http://127.0.0.1:5001/api/users/search?q=secure
Authorization: Basic <base64(admin1:StrongPass123!)>
```

- Update role (requires admin Basic auth)

```http
PUT http://127.0.0.1:5001/api/users/secure_user/role
Content-Type: application/json
Authorization: Basic <base64(admin1:StrongPass123!)>

{
  "role": "admin"
}
```

#### curl examples

```bash
curl -X POST http://127.0.0.1:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"admin1","email":"admin1@example.com","password":"StrongPass123!","role":"admin"}'

curl -u admin1:StrongPass123! http://127.0.0.1:5001/api/users

curl -u admin1:StrongPass123! "http://127.0.0.1:5001/api/users/search?q=secure"

curl -X PUT http://127.0.0.1:5001/api/users/secure_user/role \
  -u admin1:StrongPass123! \
  -H "Content-Type: application/json" \
  -d '{"role":"admin"}'
```

#### PowerShell examples

```powershell
$base = "http://127.0.0.1:5001/api"
$pair = "admin1:StrongPass123!"
$token = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($pair))
$headers = @{ Authorization = "Basic $token" }

Invoke-RestMethod -Method Get -Uri "$base/users" -Headers $headers
Invoke-RestMethod -Method Get -Uri "$base/users/search?q=secure" -Headers $headers

Invoke-RestMethod -Method Put -Uri "$base/users/secure_user/role" -Headers $headers -ContentType "application/json" -Body '{"role":"admin"}'
```

## Configuration notes

- Connection string is in [appsettings.json](appsettings.json).
- Ensure local MySQL is running and the configured database and credentials are valid.
- For production, move secrets out of appsettings into secure secret storage.

## Troubleshooting

If port 5001 is in use:

```powershell
dotnet run --urls http://127.0.0.1:5005
```

If build output is locked by a running process:

```powershell
Stop-Process -Name SafeVault -Force -ErrorAction SilentlyContinue
dotnet build
```
