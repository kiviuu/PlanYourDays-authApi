# PlanYourDays Auth Service

A lightweight authentication REST API built with .NET 8 (ASP.NET Core Minimal APIs). This service provides user registration, login, token refresh, logout and administrative operations such as updating user roles and tiers. It uses MongoDB for persistence and Hangfire for background job processing.

## Summary
- Project type: Authentication API (REST)
- Framework: .NET 8, ASP.NET Core Minimal APIs
- Language: C#

## Main libraries and technologies
- .NET 8 (ASP.NET Core Minimal APIs)
- `Microsoft.AspNetCore.Authentication.JwtBearer` — JWT Bearer authentication
- `Microsoft.IdentityModel.Tokens` — token signing and validation
- `MongoDB.Driver` — MongoDB client
- `Hangfire` + `Hangfire.Mongo` — background jobs stored in MongoDB
- `Serilog` — structured logging
- `FluentValidation` — request model validation
- `Swashbuckle.AspNetCore` (Swagger) — OpenAPI/Swagger documentation
- ASP.NET Core Typed Results (`Results` / `TypedResults`)

## Key features / endpoints
- `POST /auth/register` — register a new user
- `POST /auth/login` — login and receive access/refresh tokens
- `POST /auth/refresh` — refresh access token (requires valid refresh token)
- `POST /auth/logout` — revoke refresh token / logout
- `PUT /auth/update-user` — update user profile (requires authorization)
- `PUT /auth/update-role` — change user role (Admin only)
- `PUT /auth/update-tier` — change user tier (Admin or Moderator)

## Authentication & Authorization
- JWT access tokens signed with a symmetric key (base64 secret in configuration)
- Authorization policies:
  - `Member` — roles: `Member`, `Admin`, `Moderator`
  - `AdminOnly` — role: `Admin`
  - `AdminOrModerator` — roles: `Admin`, `Moderator`

## Background jobs
- Hangfire is configured to use MongoDB as storage.
- Example recurring job: cleanup of expired refresh tokens.

## Configuration
Typical settings live in `appsettings.json` / `appsettings.Development.json`:
- `MongoOptions` — `ConnectionString`, `DatabaseName`
- `JwtOptions` — `SecretKey`, `Issuer`, `Audience`, `Authority`, etc.
- `PasswordRequairments` — password policy options

Ensure you populate these sections before running the service.

## Logging and diagnostics
- Serilog is used for request and application logging and reads configuration from appsettings.
- Swagger is available for API exploration in development environment.

## Running locally (short)
1. Configure `appsettings.Development.json` with MongoDB connection and JWT secret (do NOT commit secrets).
2. Run a MongoDB instance locally or point to a hosted instance.
3. Build and run the project: `dotnet run` from project folder.
4. In development, Swagger UI is available to inspect endpoints.

## Notes / Limitations
- The API currently does not expose endpoints for users to update their passwords.
- There is no email verification service implemented at this time.
