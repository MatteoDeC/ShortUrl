# Deployment Guide

This guide covers deploying ShortUrl using Docker in various environments.

## Prerequisites

- Docker 20.10 or later
- Docker Compose 2.0 or later
- At least 512MB RAM available
- Port 8080 (production) or 5000 (development) available

## Quick Start

### Production Deployment

```bash
# Windows PowerShell (run from the repository root)
.\docker\deploy.ps1

# Linux/Mac
chmod +x docker/deploy.sh
./docker/deploy.sh
```

The service will be available at `http://localhost:8080`.

### Development Deployment

```bash
# Windows PowerShell
.\docker\deploy.ps1 -Environment dev

# Linux/Mac
./docker/deploy.sh --env dev
```

The service will be available at `http://localhost:5000`.

## Deployment Scripts

### deploy.ps1 (Windows)

```powershell
# Full deployment with clean build
.\deploy.ps1 -Environment prod -Clean

# Quick restart without rebuild
.\deploy.ps1 -NoBuild

# Deploy and follow logs
.\deploy.ps1 -Logs

# Development environment
.\deploy.ps1 -Environment dev -Clean -Logs
```

**Parameters**:
- `-Environment`: `dev`, `prod`, or `test` (default: `prod`)
- `-Clean`: Remove existing containers and images before deploying
- `-NoBuild`: Skip the build step (use existing image)
- `-Logs`: Follow logs after deployment

### deploy.sh (Linux/Mac)

```bash
# Full deployment with clean build
./deploy.sh --env prod --clean

# Quick restart without rebuild
./deploy.sh --no-build

# Deploy and follow logs
./deploy.sh --logs

# Development environment
./deploy.sh --env dev --clean --logs
```

**Parameters**:
- `--env`: `dev`, `prod`, or `test` (default: `prod`)
- `--clean`: Remove existing containers and images before deploying
- `--no-build`: Skip the build step (use existing image)
- `--logs`: Follow logs after deployment

## Manual Deployment

### Production

```bash
# Build the image
docker-compose build

# Start the service
docker-compose up -d

# Check health
curl http://localhost:8080/health

# View logs
docker-compose logs -f
```

### Development

```bash
# Build the image
docker-compose -f docker-compose.dev.yml build

# Start the service
docker-compose -f docker-compose.dev.yml up -d

# Check health
curl http://localhost:5000/health

# View logs
docker-compose -f docker-compose.dev.yml logs -f
```

### Testing

```bash
# Build and run the test compose stack, then run integration tests against it
docker compose -f docker/docker-compose.test.yml up -d --build
dotnet test tests/ShortUrl.IntegrationTests/ShortUrl.IntegrationTests.csproj
docker compose -f docker/docker-compose.test.yml down
```

## Docker Images

### Building Custom Image

```bash
# Build with custom tag
docker build -f docker/Dockerfile -t myregistry/shorturl:1.0.0 .

# Build with build arguments
docker build -f docker/Dockerfile \
  --build-arg BUILD_CONFIGURATION=Release \
  -t shorturl:latest .
```

### Pushing to Registry

```bash
# Tag for registry
docker tag shorturl:latest myregistry.azurecr.io/shorturl:latest

# Login to registry
docker login myregistry.azurecr.io

# Push image
docker push myregistry.azurecr.io/shorturl:latest
```

## Configuration

### Environment Variables

All configuration can be overridden with environment variables:

```bash
# docker-compose.override.yml
version: '3.8'

services:
  shorturl-api:
    environment:
      - UrlShortener__BaseUrl=https://myapp.com
      - UrlShortener__ShortCodeLength=8
      - RateLimiting__PermitLimit=20
      - RateLimiting__Window=00:02:00
      - Caching__Enabled=true
      - Caching__AbsoluteExpirationMinutes=120
      - BackgroundServices__ExpirationCleanup__IntervalMinutes=60
```

### Custom Configuration File

Mount a custom `appsettings.Production.json`:

```yaml
services:
  shorturl-api:
    volumes:
      - ./config/appsettings.Production.json:/app/appsettings.Production.json:ro
```

### Volumes

#### Logs

Logs are persisted to `./logs` directory:

```yaml
volumes:
  - ./logs:/app/logs:rw
```

Access logs:
```bash
# View all logs
tail -f logs/shorturl-*.log

# View today's logs
tail -f logs/shorturl-$(date +%Y%m%d).log
```

## Resource Limits

### Default Limits

Production deployment has these resource limits:

```yaml
deploy:
  resources:
    limits:
      cpus: '1'
      memory: 512M
    reservations:
      cpus: '0.5'
      memory: 256M
```

### Adjusting Limits

Edit `docker-compose.yml`:

```yaml
services:
  shorturl-api:
    deploy:
      resources:
        limits:
          cpus: '2'
          memory: 1G
        reservations:
          cpus: '1'
          memory: 512M
```

## Health Checks

The container includes a health check:

```yaml
healthcheck:
  test: ["CMD", "curl", "-f", "http://localhost:8080/health"]
  interval: 30s
  timeout: 5s
  retries: 3
  start_period: 10s
```

Check health status:
```bash
docker inspect --format='{{.State.Health.Status}}' shorturl-api
```

## Monitoring

### Container Logs

```bash
# Follow logs
docker-compose logs -f

# View last 100 lines
docker-compose logs --tail=100

# View specific service logs
docker-compose logs shorturl-api

# Filter by timestamp
docker-compose logs --since 2026-01-01T12:00:00
```

### Application Logs

Application logs are written to both console and files:

```bash
# View structured logs
cat logs/shorturl-20260101.log | jq .

# Search for errors
grep "Error" logs/shorturl-*.log

# Monitor in real-time
tail -f logs/shorturl-$(date +%Y%m%d).log
```

### Container Stats

```bash
# Real-time stats
docker stats shorturl-api

# One-time stats
docker stats --no-stream shorturl-api
```

### Prometheus Metrics

The container exposes Prometheus-compatible metrics at `GET /metrics` (HTTP request counters, duration histograms, in-flight requests). There is no authentication on this endpoint by default - restrict access at the network/ingress level in production, or set `Metrics__RequireApiKey=true` to require the same `X-Api-Key` header as the Admin API (needs `AdminApi:Enabled`/`AdminApi:ApiKey` configured too).

### Admin API

Bulk operations and data export are available under `/api/admin` but are **disabled by default**. To enable them, set:

```bash
AdminApi__Enabled=true
AdminApi__ApiKey=<a_long_secret_string>
```

All requests must include the `X-Api-Key` header matching the configured key; otherwise the API returns `403 Forbidden` (disabled) or `401 Unauthorized` (wrong/missing key).

## Kubernetes Deployment

Baseline manifests are provided under `docker/k8s/`:

- `deployment.yaml` - `Deployment`, `ConfigMap` (non-secret settings), and a `Secret` placeholder for the connection string and admin API key
- `service.yaml` - `ClusterIP` service plus a Prometheus-annotated service for `/metrics` scraping

Before applying, replace the placeholder values in the `Secret` (`docker/k8s/deployment.yaml`) with real values using your cluster's secret management (e.g., `kubectl create secret`, Sealed Secrets, or an external secrets operator) - do not commit real secrets to the repository.

> **SQLite + multiple replicas**: the sample `Deployment` runs `replicas: 2`. SQLite is a single-file, single-writer database and does not support concurrent access from multiple pods. If you keep the `database-provider: ""` (in-memory) or `"Sqlite"` default from the ConfigMap, either set `replicas: 1` (adding a PersistentVolumeClaim for SQLite so data survives rescheduling), or switch the provider to `SqlServer`/`MySql`/`PostgreSql` to scale horizontally.

```bash
kubectl apply -f docker/k8s/deployment.yaml
kubectl apply -f docker/k8s/service.yaml
```

## Troubleshooting

### Container Won't Start

```bash
# Check container status
docker-compose ps

# View container logs
docker-compose logs

# Inspect container
docker inspect shorturl-api

# Check Docker daemon logs
sudo journalctl -u docker.service
```

### Health Check Failing

```bash
# Manual health check
curl -v http://localhost:8080/health

# Check if port is bound
netstat -tlnp | grep 8080

# Check container logs
docker-compose logs --tail=50

# Enter container for debugging
docker exec -it shorturl-api /bin/bash
```

### Port Already in Use

```bash
# Find process using port
lsof -i :8080  # Mac/Linux
netstat -ano | findstr :8080  # Windows

# Use different port
docker-compose up -d --scale shorturl-api=1 -p 8081:8080
```

### Out of Memory

```bash
# Check memory usage
docker stats shorturl-api

# Increase memory limit in docker-compose.yml
# OR
# Increase Docker Desktop memory allocation
```

### Image Build Fails

```bash
# Clean Docker cache
docker builder prune -af

# Build with no cache
docker-compose build --no-cache

# Check .dockerignore
cat .dockerignore
```

## Maintenance

### Backup

#### Application Logs
```bash
# Backup logs directory
tar -czf shorturl-logs-$(date +%Y%m%d).tar.gz logs/
```

#### Persisted Data
`docker/docker-compose.yml` (production) defaults to `Database__Provider=Sqlite` with `Database__ConnectionString=Data Source=/app/data/shorturl.db`, and mounts `../data:/app/data:rw` so the database file survives container restarts/recreation - the schema is created automatically on first run via `EnsureCreatedAsync()`. `docker/docker-compose.dev.yml` intentionally leaves `Database:Provider` unset (in-memory) for fast, disposable local iteration. For multi-instance production deployments, switch to `SqlServer`, `MySql`, or `PostgreSql` instead of SQLite (see the [Storage Providers](../README.md#storage-providers) table in the README).

### Updates

```bash
# Pull latest code
git pull origin main

# Rebuild and restart
./deploy.sh --clean

# Or manually
docker-compose down
docker-compose build --no-cache
docker-compose up -d
```

### Cleanup

```bash
# Stop and remove containers
docker-compose down

# Remove volumes
docker-compose down -v

# Remove unused images
docker image prune -a

# Complete cleanup
docker system prune -af --volumes
```

## Production Checklist

Before deploying to production:

- [ ] Set `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Configure proper `BaseUrl` in settings
- [ ] Enable rate limiting
- [ ] Configure appropriate resource limits
- [ ] Set up log rotation
- [ ] Configure CORS for your domain
- [ ] Set up monitoring/alerting
- [ ] Test health check endpoint
- [ ] Verify SSL/TLS certificates (if behind reverse proxy)
- [ ] Document rollback procedure
- [ ] Set up automated backups

## Cloud Deployment

### Azure Container Instances

```bash
# Create resource group
az group create --name shorturl-rg --location eastus

# Create container
az container create \
  --resource-group shorturl-rg \
  --name shorturl \
  --image myregistry.azurecr.io/shorturl:latest \
  --dns-name-label shorturl-app \
  --ports 8080 \
  --environment-variables \
    ASPNETCORE_ENVIRONMENT=Production \
    UrlShortener__BaseUrl=https://shorturl-app.eastus.azurecontainer.io
```

### AWS ECS

```bash
# Create task definition
aws ecs register-task-definition --cli-input-json file://task-definition.json

# Create service
aws ecs create-service \
  --cluster my-cluster \
  --service-name shorturl \
  --task-definition shorturl:1 \
  --desired-count 1
```

### Google Cloud Run

```bash
# Build and push to GCR
gcloud builds submit --tag gcr.io/PROJECT-ID/shorturl

# Deploy to Cloud Run
gcloud run deploy shorturl \
  --image gcr.io/PROJECT-ID/shorturl \
  --platform managed \
  --region us-central1 \
  --allow-unauthenticated
```

## Reverse Proxy Setup

### Nginx

```nginx
server {
    listen 80;
    server_name shorturl.example.com;

    location / {
        proxy_pass http://localhost:8080;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

### Traefik

```yaml
services:
  shorturl-api:
    labels:
      - "traefik.enable=true"
      - "traefik.http.routers.shorturl.rule=Host(`shorturl.example.com`)"
      - "traefik.http.routers.shorturl.entrypoints=web"
      - "traefik.http.services.shorturl.loadbalancer.server.port=8080"
```

## Security Recommendations

1. **Never expose Docker socket** to containers
2. **Run as non-root user** (already configured)
3. **Use secrets** for sensitive configuration
4. **Enable SSL/TLS** with reverse proxy
5. **Implement authentication** for admin endpoints (future)
6. **Regular updates** of base images
7. **Scan images** for vulnerabilities
8. **Network isolation** between services
9. **Resource limits** to prevent DoS
10. **Monitor logs** for suspicious activity

## Performance Tuning

### Docker Settings

```bash
# Increase Docker memory (Docker Desktop)
# Settings -> Resources -> Memory: 4GB

# Adjust container resources
docker-compose up -d --scale shorturl-api=2
```

### Application Settings

```json
{
  "Caching": {
    "MaxCacheSize": 10000,
    "AbsoluteExpirationMinutes": 120
  },
  "RateLimiting": {
    "PermitLimit": 50
  }
}
```