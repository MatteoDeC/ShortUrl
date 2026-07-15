# Architecture Documentation

## Overview

ShortUrl is built using Clean Architecture principles, ensuring a maintainable, testable, and scalable codebase. The architecture emphasizes separation of concerns and independence from frameworks, UI, and databases.

## Architecture Layers

### 1. API Layer (ShortUrl.Api)

**Responsibility**: HTTP request/response handling, routing, and API-specific concerns.

**Components**:
- **Carter Modules**: Organize Minimal API endpoints
  - `UrlShortenerModule`: CRUD operations for URLs, QR code generation, click analytics
  - `RedirectModule`: Handles short code redirects
  - `AdminModule`: Key-protected bulk operations and data export (disabled by default)
- **Filters**: `ApiKeyAuthFilter` - endpoint filter guarding `/api/admin/*` routes via the `X-Api-Key` header
- **Health Checks**: Infrastructure health monitoring
- **Metrics**: Prometheus scraping endpoint at `/metrics` (`prometheus-net.AspNetCore`)
- **Middleware**: Global exception handling, request logging
- **Dependency Injection Setup**: Configures all layers

**Key Files**:
```
ShortUrl.Api/
├── Modules/
│   ├── Admin.cs                        # Admin API endpoints
│   ├── UrlShortenerModule.cs           # Main API endpoints
│   └── RedirectModule.cs               # Redirect endpoint
├── HealthChecks/
│   └── InfrastructureHealthCheck.cs
├── Extensions/
│   └── ServiceCollectionExtensions.cs
└── Program.cs                       # Application entry point
```

**Design Decisions**:
- **Carter Framework**: Provides structure to Minimal APIs without controller overhead
- **Minimal APIs**: Lightweight, performant alternative to MVC
- **No Business Logic**: All logic delegated to Core layer via MediatR

### 2. Core Layer (ShortUrl.Core)

**Responsibility**: Business logic, domain entities, and application rules.

**Components**:

#### Domain Entities
- `ShortenedUrl`: Aggregate root representing a shortened URL
  - Encapsulates business rules
  - Private setters enforce immutability
  - Factory method pattern for creation

#### Value Objects
- `UrlMetadata`: Immutable value object for URL validation and metadata
  - Regex-based validation
  - Domain blacklist
  - Equality by value

#### CQRS Handlers
Organized by feature folders:
```
Features/
├── CreateShortUrl/
│   ├── CreateShortUrlCommand.cs
│   └── CreateShortUrlHandler.cs
├── GetOriginalUrl/
│   ├── GetOriginalUrlQuery.cs
│   └── GetOriginalUrlHandler.cs
└── ...
```

#### Validators
- `CreateShortUrlRequestValidator`
- `ListUrlsRequestValidator`
- `UpdateShortUrlRequestValidator`

#### Interfaces
Define contracts for infrastructure:
- `IUrlRepository`
- `IShortCodeGenerator`
- `IUrlValidator`
- `IUrlShortenerService`
- `ICacheService`

**Design Decisions**:
- **CQRS Pattern**: Separates read and write operations for clarity
- **MediatR**: Decouples API from handlers, enables pipeline behaviors
- **Result Pattern**: Type-safe error handling without exceptions
- **FluentValidation**: Declarative, testable validation rules

### 3. Infrastructure Layer (ShortUrl.Infrastructure)

**Responsibility**: External concerns like data persistence, caching, and third-party services.

**Components**:

#### Repositories
- `InMemoryUrlRepository`: Thread-safe in-memory storage using `ConcurrentDictionary`
  - Dual indexing: by ShortCode and by Id
  - Supports filtering, pagination, and sorting
- `EfUrlRepository`: EF Core-backed relational repository (`ShortUrlDbContext`)
  - Supports SQL Server, MySQL (Pomelo), PostgreSQL (Npgsql), and SQLite
  - Selected at runtime via `Database:Provider`; falls back to `InMemoryUrlRepository` when unset
  - Filtering, sorting, and pagination translated to SQL via LINQ; `AsNoTracking()` on reads
- `InMemoryUrlClickRepository` / `EfUrlClickRepository`: click-detail storage backing the analytics timeline

#### Services
- `Base62ShortCodeGenerator`: Generates short codes using Base62 encoding
  - Thread-safe counter with `Interlocked.Increment`
  - Configurable length
- `HashBasedShortCodeGenerator`: Alternative generator using SHA256
  - Collision detection and retry logic
- `UrlValidator`: Validates URLs and custom aliases
  - Regex validation
  - Reserved word checking
- `CacheService`: Abstraction over `IMemoryCache`
  - Configurable expiration policies
  - Size-based eviction
- `UrlShortenerService`: Main business logic orchestration
  - Coordinates repository, validator, and generator
  - Implements all use cases

#### Options
- `ShortCodeOptions`: Configuration for code generation
- `CacheOptions`: Configuration for caching behavior
- `DatabaseOptions`: Selected provider and connection string
- `AdminApiOptions`: Enables/disables the admin surface and its shared API key

#### Background Services
- `ExpirationCleanupService`: Periodic cleanup of expired URLs
  - Uses `PeriodicTimer` for efficient scheduling
  - Scoped service resolution

**Design Decisions**:
- **Repository Pattern**: Abstracts data access, enables easy swapping of storage
- **Options Pattern**: Type-safe configuration binding
- **Strategy Pattern**: Multiple code generation strategies
- **Background Services**: Offload non-critical tasks from request pipeline

### 4. Contracts Layer (ShortUrl.Contracts)

**Responsibility**: Shared DTOs and models used across layers.

**Components**:

#### Request Models
- `CreateShortUrlRequest`
- `UpdateShortUrlRequest`
- `ListUrlsRequest`

#### Response Models
- `ShortUrlResponse`
- `UrlStatisticsResponse`
- `PagedResponse<T>`
- `ApiResponse<T>`: Generic wrapper for API responses

**Design Decisions**:
- **Record Types**: Immutable DTOs with value equality
- **Required Properties**: Leverage C# 11 required members for compile-time safety
- **Separation from Domain**: DTOs are independent of domain entities

## Design Patterns

### 1. Clean Architecture
- **Dependency Rule**: Dependencies point inward (API → Core ← Infrastructure)
- **Core Independence**: Core has no dependencies on other layers
- **Framework Independence**: Business logic doesn't depend on ASP.NET Core

### 2. CQRS (Command Query Responsibility Segregation)
- Commands: Mutate state (Create, Delete)
- Queries: Read state (Get, List)
- Separate handlers for each operation
- Enables independent scaling and optimization

### 3. Repository Pattern
- Abstracts data access logic
- Enables unit testing with mock repositories
- Supports multiple storage implementations

### 4. Result Pattern
- Type-safe error handling using `CSharpFunctionalExtensions`
- Avoids exception-based control flow
- Explicit success/failure states

### 5. Options Pattern
- Type-safe configuration
- Supports validation
- Enables configuration reloading

### 6. Strategy Pattern
- Multiple short code generation strategies
- Easy to add new algorithms

### 7. Factory Method Pattern
- `ShortenedUrl.Create()` ensures valid entity creation
- Validates invariants before construction

### 8. Dependency Injection
- Constructor injection throughout
- Extension methods organize service registration
- Scoped, transient, and singleton lifetimes used appropriately

## Data Flow

### Create Short URL
```
HTTP POST /api/shorten
    ↓
UrlShortenerModule (API)
    ↓
CreateShortUrlCommand (via MediatR)
    ↓
CreateShortUrlHandler (Core)
    ↓
UrlShortenerService (Infrastructure)
    ↓ (validates)
IUrlValidator
    ↓ (generates)
IShortCodeGenerator
    ↓ (persists)
IUrlRepository
    ↓
Return ShortUrlResponse
```

### Redirect to Original URL
```
HTTP GET /{shortCode}
    ↓
RedirectModule (API)
    ↓
GetOriginalUrlQuery (via MediatR)
    ↓
GetOriginalUrlHandler (Core)
    ↓
UrlShortenerService (Infrastructure)
    ↓ (check cache)
ICacheService
    ↓ (if miss, fetch from storage)
IUrlRepository
    ↓ (record click)
ShortenedUrl.RecordClick()
    ↓
HTTP 302 Redirect
```

## Thread Safety

### Concurrent Dictionary
- `InMemoryUrlRepository` uses `ConcurrentDictionary` for thread-safe operations
- Dual indexing maintained atomically

### Interlocked Operations
- `Base62ShortCodeGenerator` uses `Interlocked.Increment` for counter

### Immutability
- Domain entities use private setters
- Value objects are immutable
- DTOs are immutable records

## Error Handling

### Validation Errors
- FluentValidation returns structured error details
- HTTP 400 Bad Request with `ValidationProblemDetails`

### Business Logic Errors
- Result pattern propagates errors without exceptions
- HTTP 404 Not Found for missing resources
- HTTP 410 Gone for expired/inactive URLs

### Unhandled Exceptions
- Global exception handler in middleware
- Returns `ProblemDetails` with appropriate status codes
- Logs full exception details
- Hides internal details in production

## Caching Strategy

### Cache Keys
- Format: `url:{shortCode}`
- Contains only the original URL string

### Cache Behavior
- Read-through cache on redirects
- Cache hit: Skip repository, still update click count
- Cache miss: Fetch from repository, populate cache
- Expiration: Configurable absolute and sliding

### Cache Invalidation
- Explicit removal on delete operations
- Time-based expiration for stale data

## Testing Strategy

### Unit Tests
- Test individual components in isolation
- Mock dependencies with NSubstitute
- Focus on business logic and edge cases
- Generate test data with Bogus

### Integration Tests
- Test entire request/response pipeline
- Use `WebApplicationFactory` for in-memory hosting
- Real implementations (no mocks)
- Test HTTP behaviors, status codes, and serialization

### Test Organization
```
tests/
├── ShortUrl.UnitTests/
│   ├── Services/           # Service logic tests
│   ├── Repositories/       # Repository behavior tests
│   └── Validators/         # Validation rule tests
└── ShortUrl.IntegrationTests/
    └── ApiTests/           # End-to-end API tests
```

## Configuration Management

### Hierarchy
1. `appsettings.json`: Base configuration
2. `appsettings.{Environment}.json`: Environment-specific overrides
3. Environment variables: Runtime overrides
4. Command-line arguments: Highest priority

### Sections
- `UrlShortener`: Core application settings
- `RateLimiting`: Rate limit configuration
- `Caching`: Cache behavior settings
- `BackgroundServices`: Background task configuration
- `Serilog`: Logging configuration

## Scalability Considerations

### Current Limitations
- The library default (`appsettings.json`, no `Database:Provider`) is in-memory and loses data on restart - intentional for zero-dependency local dev/tests; the Docker/production compose file overrides this to SQLite
- SQLite (the Docker default) is single-file/single-writer: safe for one instance, not for multiple replicas/containers sharing the same database
- Relational storage (SQL Server/MySQL/PostgreSQL/SQLite) is available via EF Core but uses `EnsureCreatedAsync()` rather than versioned migrations
- No distributed cache; `IMemoryCache` is per-instance, so horizontal scaling with the cache enabled can serve stale data across replicas

### Future Enhancements
- EF Core migrations for schema versioning (currently `EnsureCreatedAsync()`)
- Distributed caching (Redis) for multi-instance deployments
- Support horizontal scaling with shared cache/storage

### Performance Optimizations
- Response compression enabled
- Memory cache for hot data
- Efficient Base62 encoding
- Pagination for list endpoints

## Security Considerations

### Input Validation
- FluentValidation on all inputs
- URL format validation
- Custom alias sanitization
- Domain blacklist

### Rate Limiting
- Fixed window counter per IP
- Configurable limits
- Prevents abuse

### CORS
- Configurable allowed origins
- Supports credentials

### Docker Security
- Non-root user in container
- Minimal base image (aspnet)
- Health checks for monitoring

## Logging and Observability

### Structured Logging
- Serilog with structured events
- Console and file sinks
- Request/response logging
- Enrichment with context (machine name, environment)

### Health Checks
- `/health` endpoint
- Infrastructure health monitoring
- Includes URL count and timestamp

### Metrics
- `/metrics` endpoint (Prometheus text format) via `prometheus-net.AspNetCore`
- Standard HTTP metrics: request count, duration histograms, in-flight requests
- Not authenticated by default; set `Metrics:RequireApiKey=true` to gate it behind the same admin `X-Api-Key`, or restrict network access in production

### Future Observability
- Distributed tracing (OpenTelemetry)
- Application Insights integration

## Deployment

### Docker
- Multi-stage build for optimized image size
- Non-root user for security
- Health check for container orchestration
- Environment-based configuration

### Kubernetes
- Baseline manifests under `docker/k8s/` (`Deployment`, `ConfigMap`, `Secret` placeholder, `Service`)
- Readiness/liveness probes against `/health`
- Prometheus scrape annotations for `/metrics`

## Extension Points

### Add New Storage Backend
1. Implement `IUrlRepository`
2. Register in `ServiceCollectionExtensions`
3. Configure connection string in `appsettings.json`

### Add New Code Generation Strategy
1. Implement `IShortCodeGenerator`
2. Register in `ServiceCollectionExtensions`
3. Select via configuration

### Add New Validation Rules
1. Create validator class inheriting `AbstractValidator<T>`
2. Add rules in constructor
3. Automatically discovered by FluentValidation

### Add New Feature
1. Create feature folder in `Core/Features`
2. Add Command/Query and Handler
3. Create Carter module endpoint in `Api/Modules`
4. Add integration tests

## Conclusion

ShortUrl demonstrates modern .NET development practices with a focus on maintainability, testability, and scalability. The architecture supports future growth while maintaining a clean, understandable codebase.