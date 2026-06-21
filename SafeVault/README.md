# SafeVault

Docs note: This file is synchronized with the root README.

SafeVault is a .NET 10 ASP.NET Core minimal API application.

## What the project contains

SafeVault includes:

- HTTP endpoints for submit, list, search, register, and login flows.
- MySQL persistence using parameterized queries.
- Input validation that rejects suspicious SQL/XSS-like payloads.
- Password hashing and verification using PBKDF2 with per-password salt.
- Static HTML form UI served by ASP.NET Core.
- NUnit tests that cover validation and password hashing behavior.

## Main structure

- Entry point and startup wiring: [Program.cs](Program.cs)
- Endpoint mappings: [Endpoints/UserEndpoints.cs](Endpoints/UserEndpoints.cs)
- Repository contract: [Data/ISafeVaultRepository.cs](Data/ISafeVaultRepository.cs)
- MySQL repository implementation: [Data/SafeVaultRepository.cs](Data/SafeVaultRepository.cs)
- Input validation: [Security/InputValidator.cs](Security/InputValidator.cs)
- Password hashing: [Security/PasswordHasher.cs](Security/PasswordHasher.cs)
- Test suite: [Tests/TestInputValidation.cs](Tests/TestInputValidation.cs)
- Static form page: [wwwroot/webform.html](wwwroot/webform.html)

## Runtime behavior

On startup, the app:

1. Reads ConnectionStrings:SafeVaultDb from appsettings.
2. Registers the repository in dependency injection.
3. Ensures database schema exists and adds PasswordHash column if missing.
4. Migrates legacy submissions records into Users when applicable.
5. Serves static files and defaults to webform.html.

## API endpoints

- POST /submit: accepts form-urlencoded or JSON user submission.
- GET /users: returns saved users ordered by newest first.
- GET /users/search?q=<term>: search by username or email with validated input.
- POST /register: validates credentials, hashes password, stores user.
- POST /login: validates credentials and verifies hashed password.

## Quick start

```powershell
cd "C:\Users\Admin\Desktop\.NET Development\Security&Authentication\SafeVaultProject\SafeVault"
dotnet restore
dotnet run --urls http://127.0.0.1:5001
```

Then open:

- http://127.0.0.1:5001/

## How to test

### 1. Run automated tests

From the project directory:

```powershell
cd "C:\Users\Admin\Desktop\.NET Development\Security&Authentication\SafeVaultProject\SafeVault"
dotnet test
```

Current local verification in this workspace:

- Total tests: 18
- Failed: 0
- Succeeded: 18

### 2. Manual testing in browser

1. Start the app:

```powershell
dotnet run --urls http://127.0.0.1:5001
```

2. Open http://127.0.0.1:5001/.
3. Submit the form with valid values and verify success message.
4. Try malicious payloads such as script tags and verify rejection.

### 3. Manual API testing

Use Postman, VS Code REST client, or curl.

- Submit user

```http
POST http://127.0.0.1:5001/submit
Content-Type: application/json

{
  "username": "secure_user",
  "email": "secure.user@example.com"
}
```

- List users

```http
GET http://127.0.0.1:5001/users
```

- Search users

```http
GET http://127.0.0.1:5001/users/search?q=secure
```

- Register

```http
POST http://127.0.0.1:5001/register
Content-Type: application/json

{
  "username": "secure_user",
  "email": "secure.user@example.com",
  "password": "StrongPass123!"
}
```

- Login

```http
POST http://127.0.0.1:5001/login
Content-Type: application/json

{
  "username": "secure_user",
  "password": "StrongPass123!"
}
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
