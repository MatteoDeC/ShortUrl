# ShortUrl - Modern URL Shortener

A production-ready URL shortener built with .NET 10, featuring Clean Architecture, CQRS pattern, and comprehensive testing.

## Features

### Core Functionality
- URL shortening with automatic code generation
- Custom alias support
- Configurable expiration dates
- QR Code generation
- Click tracking and analytics
- Soft delete functionality
- Thread-safe in-memory storage
- RESTful API design

### Technical Specifications
- Clean Architecture
- CQRS pattern with MediatR
- Carter for organized Minimal APIs
- FluentValidation for input validation
- Rate limiting to prevent abuse
- Structured logging with Serilog
- Health checks for monitoring
- Prometheus metrics at `/metrics`
- Optional key-protected Admin API for bulk operations and data export
- Configurable persistence (in-memory or SQL Server / MySQL / PostgreSQL / SQLite via EF Core)
- Comprehensive unit and integration tests
- Docker support with multi-stage builds

## Quick Start

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Docker (optional, for containerization)

### Local Development

1. Clone the repository
```bash
git clone https://github.com/MatteoDeC/ShortUrl.git
cd ShortUrl
```

2. Restore dependencies
```bash
dotnet restore
```

3. Run the application
```bash
dotnet run --project src/ShortUrl.Api/ShortUrl.Api.csproj
```

The API will be available at `https://localhost:8080` with Swagger UI at the root.

### Using Docker

```bash
# Build and run with Docker Compose
docker compose -f docker/docker-compose.yml up -d

# View logs
docker compose -f docker/docker-compose.yml logs -f

# Stop
docker compose -f docker/docker-compose.yml down
```

Or use the provided deployment scripts (from the repository root):

```powershell
# Windows PowerShell
.\docker\deploy.ps1
```

```bash
# Linux/Mac
chmod +x docker/deploy.sh
./docker/deploy.sh
```

The API will be available at `http://localhost:8080`.

## API Usage

### Create a Short URL

```bash
curl -X POST https://localhost:8080/api/shorten \
  -H "Content-Type: application/json" \
  -d '{
    "originalUrl": "https://example.com/very/long/url/path",
    "customAlias": "mylink",
    "expiresInDays": 30
  }'
```

Response:
```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "shortCode": "mylink",
    "shortUrl": "https://localhost:8080/mylink",
    "originalUrl": "https://example.com/very/long/url/path",
    "customAlias": "mylink",
    "createdAt": "2026-01-01T12:00:00Z",
    "expiresAt": "2026-01-31T12:00:00Z",
    "isActive": true,
    "clickCount": 0
  },
  "error": null,
  "timestamp": "2026-01-01T12:00:00Z"
}
```

### Redirect to Original URL

```bash
curl -L https://localhost:8080/mylink
```

This will redirect (302) to the original URL and increment the click counter.

### Get URL Information

```bash
curl https://localhost:8080/api/urls/mylink
```

Response:
```json
{
  "success": true,
  "data": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "shortCode": "mylink",
    "shortUrl": "https://localhost:8080/mylink",
    "originalUrl": "https://example.com/very/long/url/path",
    "customAlias": "mylink",
    "createdAt": "2026-01-01T12:00:00Z",
    "expiresAt": "2026-01-31T12:00:00Z",
    "isActive": true,
    "clickCount": 5
  }
}
```

### Get Statistics

```bash
curl https://localhost:8080/api/urls/mylink/stats
```

Response:
```json
{
  "success": true,
  "data": {
    "shortCode": "mylink",
    "originalUrl": "https://example.com/very/long/url/path",
    "clickCount": 5,
    "createdAt": "2026-01-01T12:00:00Z",
    "lastAccessedAt": "2026-01-01T14:30:00Z",
    "daysSinceCreation": 1,
    "averageClicksPerDay": 5.0,
    "isExpired": false,
    "expiresAt": "2026-01-31T12:00:00Z"
  }
}
```

### List URLs

```bash
curl "https://localhost:8080/api/urls?page=1&pageSize=10&isActive=true&sortBy=ClickCount&ascending=false"
```

Response:
```json
{
  "success": true,
  "data": {
    "items": [...],
    "page": 1,
    "pageSize": 10,
    "totalCount": 25,
    "totalPages": 3,
    "hasNextPage": true,
    "hasPreviousPage": false
  }
}
```

### Delete URL

```bash
curl -X DELETE https://localhost:8080/api/urls/mylink
```

Returns 204 No Content on success.

## Configuration

Configuration is managed through `appsettings.json`:

### Storage Providers

`Database:Provider` selects the persistence backend. The bundled `appsettings.json` default is **empty (in-memory)** so `dotnet run`/tests work with zero external dependencies; the Docker/production compose file (`docker/docker-compose.yml`) overrides this to **SQLite** with a persisted volume. Pick deliberately for your deployment:

| Provider value | Backend         | Data survives restart? | Multi-instance safe?      | When to use                                                              |
| -------------- | --------------- | ---------------------- | ------------------------- | ------------------------------------------------------------------------ |
| _(empty)_      | In-memory       | No                     | No                        | Local development, ephemeral demos, CI/integration tests                 |
| `Sqlite`       | SQLite file     | Yes (with a volume)    | No (single instance only) | **Default for Docker Compose / single-container production deployments** |
| `SqlServer`    | SQL Server      | Yes                    | Yes                       | Production with multiple replicas / existing SQL Server infrastructure   |
| `MySql`        | MySQL / MariaDB | Yes                    | Yes                       | Production with multiple replicas / existing MySQL infrastructure        |
| `PostgreSql`   | PostgreSQL      | Yes                    | Yes                       | Production with multiple replicas / existing PostgreSQL infrastructure   |

Example connection strings:

| Provider value | Example connection string                                          |
| -------------- | ------------------------------------------------------------------ |
| `SqlServer`    | `Server=localhost;Database=ShortUrl;Trusted_Connection=True;`      |
| `MySql`        | `Server=localhost;Database=ShortUrl;User=root;Password=...;`       |
| `PostgreSql`   | `Host=localhost;Database=ShortUrl;Username=postgres;Password=...;` |
| `Sqlite`       | `Data Source=/app/data/shorturl.db`                                |

> Kubernetes note: SQLite is a single-file/single-writer database - it is **not** safe with more than one pod replica. For the manifests under `docker/k8s/`, either keep `replicas: 1` with a PersistentVolumeClaim, or switch to `SqlServer`/`MySql`/`PostgreSql` for horizontal scaling.

### Environment Variables

You can override configuration with environment variables:

```bash
export UrlShortener__BaseUrl="https://myapp.com"
export RateLimiting__PermitLimit=20
export Caching__Enabled=false
```

## Testing

### Run All Tests

```bash
dotnet test
```

### Run with Coverage

```bash
dotnet test --collect:"XPlat Code Coverage"
```

### Run Only Unit Tests

```bash
dotnet test tests/ShortUrl.UnitTests/ShortUrl.UnitTests.csproj
```

### Run Only Integration Tests

```bash
# Start the API
dotnet run --project src/ShortUrl.Api/ShortUrl.Api.csproj

# In another terminal
dotnet test tests/ShortUrl.IntegrationTests/ShortUrl.IntegrationTests.csproj
```

### Run Integration Tests with Docker

```bash
# Build and run the container, then point the integration test project at it
docker compose -f docker/docker-compose.test.yml up -d --build
dotnet test tests/ShortUrl.IntegrationTests/ShortUrl.IntegrationTests.csproj
docker compose -f docker/docker-compose.test.yml down
```

## Admin API

Disabled by default. Enable it with configuration/environment variables and a strong, unique API key before exposing it:

```bash
export AdminApi__Enabled=true
export AdminApi__ApiKey="<a long random secret>"
```

All admin routes require the `X-Api-Key` header:

```bash
curl -H "X-Api-Key: <a long random secret>" "https://localhost:8080/api/admin/export?format=csv"

curl -X POST -H "X-Api-Key: <a long random secret>" -H "Content-Type: application/json" \
  -d '{"shortCodes":["mylink","other"]}' \
  https://localhost:8080/api/admin/urls/bulk-delete
```

## Monitoring

Prometheus-compatible metrics (HTTP request counters, duration histograms) are exposed at `/metrics`. Not authenticated by default - either restrict access at the network/ingress level, or set `Metrics__RequireApiKey=true` to require the same `X-Api-Key` header as the Admin API (needs `AdminApi:Enabled`/`AdminApi:ApiKey` configured too):

```bash
export AdminApi__Enabled=true
export AdminApi__ApiKey="<a long random secret>"
export Metrics__RequireApiKey=true
```

## Production Checklist

Before exposing this publicly, review:

- [ ] `UrlShortener:BaseUrl` set to your real public domain (not `localhost`)
- [ ] `Cors:AllowedOrigins` restricted to your real frontend origin(s)
- [ ] `Database:Provider`/`Database:ConnectionString` set deliberately (see [Storage Providers](#storage-providers) above) - do not ship with the in-memory default
- [ ] `/metrics` restricted via network/ingress or `Metrics:RequireApiKey`
- [ ] Admin API left disabled, or enabled with a strong random `AdminApi:ApiKey`
- [ ] Kubernetes `Secret` placeholders in `docker/k8s/deployment.yaml` replaced with real values via your cluster's secret manager (never committed to git)

## Project Structure

```
ShortUrl/
├── src/
│   ├── ShortUrl.Api/              # API Layer (Minimal APIs with Carter)
│   ├── ShortUrl.Core/             # Domain Layer (Entities, Handlers, Validators)
│   ├── ShortUrl.Infrastructure/   # Infrastructure Layer (Repositories, Services)
│   └── ShortUrl.Contracts/        # Shared DTOs and Models
├── tests/
│   ├── ShortUrl.UnitTests/        # Unit Tests
│   └── ShortUrl.IntegrationTests/ # Integration Tests
├── docker/
│   └── Dockerfile                 # Multi-stage Docker build
└── docs/                          # Additional documentation
```

## Technology Stack

- **.NET 10** - Latest .NET platform
- **Carter** - Minimal API organization
- **MediatR** - CQRS implementation
- **FluentValidation** - Input validation
- **CSharpFunctionalExtensions** - Result pattern
- **Serilog** - Structured logging
- **xUnit** - Testing framework
- **FluentAssertions** - Fluent test assertions
- **NSubstitute** - Mocking framework
- **Bogus** - Test data generation
- **Docker** - Containerization

## Performance

- Response time: <50ms (p95)
- Thread-safe operations with ConcurrentDictionary
- Efficient in-memory caching
- Response compression (Gzip/Brotli)

## Security

- Input validation on all endpoints
- Rate limiting per IP address
- CORS configuration
- Non-root Docker user
- No sensitive data in logs

## Architecture

For detailed architecture documentation, see [ARCHITECTURE.md](docs/ARCHITECTURE.md).

## API Documentation

For detailed API documentation with request/response examples, see [API.md](docs/API.md).

## Contributing

Contributions are welcome! Please follow these steps:

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

- Repository: [github.com/MatteoDeC/ShortUrl](https://github.com/MatteoDeC/ShortUrl)