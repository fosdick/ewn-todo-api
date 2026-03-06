# EWN Todo API

A TodoMVC REST API built with C# and .NET 9, featuring full CRUD operations, filtering, sorting, pagination, and API documentation via Swagger.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Docker (optional — for containerized startup)

## Quick Start

### Run with .NET CLI

```bash
dotnet run --project EwnTodoApi
```

The API will be available at `http://localhost:5079`.

### Run with Docker

```bash
docker compose up --build
```

The API will be available at `http://localhost:8080`.

## Running Tests

```bash
dotnet test
```

## API Documentation

Once the API is running, Swagger UI is available at:

- .NET CLI: `http://localhost:5079/swagger`
- Docker: `http://localhost:8080/swagger`

## API Endpoints

All endpoints are prefixed with `/api/v1`.

### Todo Lists

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/lists` | Create a new todo list |
| GET | `/api/v1/lists` | Get all todo lists |

### Todos

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/lists/{listId}/todos` | Create a new todo |
| GET | `/api/v1/lists/{listId}/todos` | Get todos (with filtering, sorting, pagination) |
| GET | `/api/v1/lists/{listId}/todos/{todoId}` | Get a specific todo |
| PUT | `/api/v1/lists/{listId}/todos/{todoId}` | Update a todo |
| DELETE | `/api/v1/lists/{listId}/todos/{todoId}` | Delete a todo |
| PUT | `/api/v1/lists/{listId}/todos/mark-all-completed` | Mark all todos as completed |
| DELETE | `/api/v1/lists/{listId}/todos/completed` | Delete all completed todos |

### Query Parameters (GET todos)

| Parameter | Default | Options |
|-----------|---------|---------|
| `status` | all | `all`, `active`, `completed` |
| `page` | 1 | Any integer > 0 |
| `pageSize` | 10 | 1–100 |
| `sortBy` | createdAt | `createdAt`, `title`, `updatedAt` |
| `sortDirection` | asc | `asc`, `desc` |

## Design Decisions

**In-memory data store** — Uses `ConcurrentDictionary` for thread-safe storage. This keeps the project focused on API design without database setup overhead. A real implementation would swap in EF Core or Dapper behind the same `ITodoService` interface.

**Controller pattern** — Traditional MVC controllers were chosen over minimal APIs for their built-in model validation, attribute routing, and clear separation of concerns — a better fit for a project of this scope.

**Interface-based service layer** — `ITodoService` decouples business logic from controllers, making the code testable without mocking HTTP infrastructure. Service tests run fast and validate logic directly.

**URL path versioning** — `api/v1/...` is the most readable and widely-used versioning strategy. The `Asp.Versioning` library reports supported versions in response headers for client discoverability.

**Validation approach** — DataAnnotations on DTOs for declarative validation (`[Required]`, `[MaxLength]`), enforced automatically by `[ApiController]`. Query parameter validation is handled explicitly in the controller for finer control.

**Rate limiting** — Built-in .NET 9 middleware with a fixed-window limiter (100 requests/minute per IP). Demonstrates awareness of production concerns without over-engineering.

## Stretch Goals Implemented

- API versioning via URL path segments (`Asp.Versioning.Mvc`)
- Rate limiting middleware (built-in .NET 9, 100 req/min per IP)
- Docker + docker-compose for single-command startup
- Comprehensive test suite (service unit tests, controller tests, integration tests)
