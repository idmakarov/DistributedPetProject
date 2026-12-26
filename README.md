# Distributed Auth & Audit System

A distributed microservices pet project built with **.NET 10**, **Domain-Driven Design (DDD)**, **RabbitMQ**, **PostgreSQL**, and an **Avalonia UI** desktop client.

The system demonstrates end-to-end authentication with JWT token rotation, reliable event-driven communication using the Transactional Outbox pattern, and an independent audit service that tracks user security events.

---

## 🏗 Architecture Overview

The solution is split into two backend microservices, a shared contracts library, and a cross-platform desktop client:

```text
┌─────────────────┐      HTTP / JWT      ┌───────────────────┐
│                 │ ───────────────────► │     Auth.Api      │
│   DesktopApp    │                      │  (DDD / Outbox)   │
│  (Avalonia UI)  │                      └─────────┬─────────┘
│                 │                                │
│                 │                        Publish │ (MassTransit)
│                 │                                ▼
│                 │      HTTP / JWT      ┌───────────────────┐
│                 │ ◄──────────────────► │     RabbitMQ      │
└─────────────────┘                      └─────────┬─────────┘
         │                                         │
         │ GET /api/audit/users/{id}       Consume │
         ▼                                         ▼
┌─────────────────┐                      ┌───────────────────┐
│   PostgreSQL    │ ◄─────────────────── │     Audit.Api     │
│   (audit_db)    │      EF Core         │  (Vertical Slice) │
└─────────────────┘                      └───────────────────┘
```

### Solution Structure

* **`Auth.Domain`** — Core domain layer with zero external dependencies. Contains the `User` aggregate root, `RefreshToken` entity, domain invariants and domain events.
* **`Auth.Application`** — Business use cases (`Register`, `Login`, `Refresh`, `Logout`) and repository/security abstractions.
* **`Auth.Infrastructure`** — EF Core persistence (`auth_db`), BCrypt password hashing, JWT generation, and MassTransit + RabbitMQ configuration with EF Core Transactional Outbox.
* **`Auth.Api`** — Minimal API endpoints, FluentValidation endpoint filters.
* **`Audit.Api`** — Lightweight microservice consuming `AuditEventMessage` events from RabbitMQ and storing idempotent security logs in `audit_db`.
* **`Common`** — Shared DTOs, RabbitMQ message contracts, reusable ASP.NET Core extension methods (`AddJwtAuthentication`, `AddSwaggerWithJwt`), and global RFC 7807 `ProblemDetails` exception handling.
* **`DesktopApp`** — Cross-platform Avalonia UI desktop client featuring encrypted local session persistence, automatic `401` token refresh, and an activity log viewer.
* **`tests/Auth.Domain.UnitTests`** — xUnit test suite covering domain rules and token rotation logic.

---

## 🚀 Tech Stack

### Backend
* **.NET 10 / ASP.NET Core Minimal APIs**
* **Entity Framework Core** + **PostgreSQL 17**
* **MassTransit (v8.x)** + **RabbitMQ 4** (with EF Core Transactional Outbox)
* **JWT Bearer Authentication** (Access + Refresh token rotation)
* **BCrypt.Net** (Password hashing)
* **FluentValidation** (Request payload validation)
* **Swashbuckle / OpenAPI** (Swagger UI with Bearer auth support)

### Desktop Client
* **Avalonia UI** (Cross-platform desktop framework)
* **CommunityToolkit.Mvvm** (Source-generated `ObservableObject` & `RelayCommand`)
* **Microsoft.AspNetCore.DataProtection** (Encrypted local token storage for auto-login)
* **Custom `DelegatingHandler`** (Thread-safe automatic `401 Unauthorized` token refresh)

### Infrastructure & Testing
* **Docker & Docker Compose** (Multi-stage builds, health checks, automated EF Core migrations on startup)
* **xUnit** (Domain unit testing)

---

## 🛠️ Getting Started

### Prerequisites
* [Docker](https://docker.com) & Docker Compose
* [.NET 10 SDK](https://microsoft.com) (to run unit tests or the desktop client locally)

### 1. Run Backend Services via Docker Compose
From the root of the repository, build and start `Auth.Api`, `Audit.Api`, `PostgreSQL`, and `RabbitMQ`:

```bash
docker compose up --build
```

Once running, the following endpoints are available:
* **Auth Service Swagger UI:** `http://localhost:5000/swagger` (Health: `http://localhost:5000/health`)
* **Audit Service Swagger UI:** `http://localhost:5001/swagger` (Health: `http://localhost:5001/health`)
* **RabbitMQ Management Console:** `http://localhost:15672` (default credentials: `guest` / `guest`)

*(EF Core migrations are applied automatically to both `auth_db` and `audit_db` when the containers start).*

### 2. Run the Desktop Client
In a separate terminal, launch the Avalonia desktop application:

```bash
dotnet run --project DesktopApp
```

### 3. Run Domain Unit Tests
```bash
dotnet test
```

---

## ✨ Key Features Implemented

* **Stateful Refresh Token Rotation:** Issuing a new token pair via `/api/auth/refresh` immediately revokes the old refresh token to prevent replay attacks.
* **Transactional Outbox:** `Auth.Api` saves user changes and outgoing audit events in a single atomic PostgreSQL transaction, guaranteeing message delivery even if RabbitMQ is temporarily offline.
* **Idempotent Audit Consumer:** `Audit.Api` uses the event's `EventId` as the primary key to safely ignore duplicate message deliveries.
* **Cross-Service Authorization:** Both `Auth.Api` and `Audit.Api` validate stateless JWTs independently without synchronous inter-service HTTP calls.
* **Seamless Desktop UX:** The desktop client encrypts session tokens on disk, restores sessions automatically on startup, parses `ProblemDetails` validation errors for the UI, and transparently refreshes expired JWTs on `401` responses.
* **Service Health Checks:** Both microservices expose `/health` endpoints reporting real-time connectivity status for PostgreSQL and RabbitMQ, integrated with Docker Compose health checks.

