# SafeVaultProject

This workspace contains a separated SafeVault backend API and frontend app.

## What the project contains

SafeVault includes:

- A backend ASP.NET Core minimal API project in [SafeVault-backend](SafeVault-backend).
- A separate static frontend app in [SafeVault-frontend](SafeVault-frontend).
- HTTP API endpoints under the `/api` path.
- MySQL persistence using parameterized queries.
- Input validation that rejects suspicious SQL/XSS-like payloads.
- Password hashing and verification using PBKDF2 with per-password salt.
- NUnit tests that cover validation and password hashing behavior.

## Main structure

- Main app: [SafeVault-backend](SafeVault-backend)
- Separate frontend app: [SafeVault-frontend](SafeVault-frontend)
- Entry point and startup wiring: [SafeVault-backend/Program.cs](SafeVault-backend/Program.cs)
- Endpoint mappings: [SafeVault-backend/Endpoints/UserEndpoints.cs](SafeVault-backend/Endpoints/UserEndpoints.cs)
- Repository contract: [SafeVault-backend/Data/ISafeVaultRepository.cs](SafeVault-backend/Data/ISafeVaultRepository.cs)
- MySQL repository implementation: [SafeVault-backend/Data/SafeVaultRepository.cs](SafeVault-backend/Data/SafeVaultRepository.cs)
- Input validation: [SafeVault-backend/Security/InputValidator.cs](SafeVault-backend/Security/InputValidator.cs)
- Password hashing: [SafeVault-backend/Security/PasswordHasher.cs](SafeVault-backend/Security/PasswordHasher.cs)
- Test suite: [SafeVault-backend/Tests/TestInputValidation.cs](SafeVault-backend/Tests/TestInputValidation.cs)

## Runtime behavior

On startup, the backend app:

1. Reads `ConnectionStrings:SafeVaultDb` from appsettings.
2. Registers the repository in dependency injection.
3. Ensures database schema exists (and adds PasswordHash column if missing).
4. Migrates legacy `submissions` records into `Users` when applicable.
5. Enables CORS and maps API routes under `/api`.

## API endpoints

- `POST /api/submissions`: accepts form-urlencoded or JSON user submission.
- `GET /api/users`: returns saved users ordered by newest first.
- `GET /api/users/search?q=<term>`: search by username/email.
- `PUT /api/users/{username}/role`: admin-only role assignment.
- `POST /api/auth/register`: validates credentials, hashes password, stores user.
- `POST /api/auth/login`: validates credentials and verifies hashed password.

## Quick start

```powershell
cd "SafeVault-backend"
dotnet restore
dotnet run --urls http://127.0.0.1:5001
```

Run frontend separately:

```powershell
cd "SafeVault-frontend"
python -m http.server 5500
```

Then open `http://127.0.0.1:5500/`.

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

2. Start frontend static server:

```powershell
cd "C:\Users\Admin\Desktop\.NET Development\Security&Authentication\SafeVaultProject\SafeVault-frontend"
python -m http.server 5500
```

3. Open `http://127.0.0.1:5500/`.
4. Verify frontend can register a user via backend API.

### 3. Manual API testing

Use Postman, VS Code REST client, or curl.

- Submit user

```http
POST http://127.0.0.1:5001/api/submissions
Content-Type: application/json

{
	"username": "secure_user",
	"email": "secure.user@example.com"
}
```

- List users

```http
GET http://127.0.0.1:5001/api/users
```

- Search users

```http
GET http://127.0.0.1:5001/api/users/search?q=secure
```

- Register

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
	"username": "secure_user",
	"password": "StrongPass123!"
}
```

## Configuration notes

- Connection string is in [SafeVault-backend/appsettings.json](SafeVault-backend/appsettings.json).
- Ensure local MySQL is running and the configured database/user credentials are valid.
- For production, move secrets out of appsettings into secure secret storage.

## Full project documentation

For deeper details, see [SafeVault-backend/README.md](SafeVault-backend/README.md).
