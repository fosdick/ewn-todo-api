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

## Running Tests

```bash
dotnet test
```

## API Documentation

Once the API is running, Swagger UI is available at:

```
http://localhost:5079/swagger
```
