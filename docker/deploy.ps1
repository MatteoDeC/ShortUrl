# ShortUrl Deployment Script
param(
    [Parameter(Mandatory = $false)]
    [ValidateSet('dev', 'prod', 'test')]
    [string]$Environment = 'prod',
    
    [Parameter(Mandatory = $false)]
    [switch]$Clean,
    
    [Parameter(Mandatory = $false)]
    [switch]$NoBuild,
    
    [Parameter(Mandatory = $false)]
    [switch]$Logs
)

$ErrorActionPreference = "Stop"

# Get script directory and move to project root
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptPath
Set-Location $projectRoot

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "ShortUrl Deployment Script" -ForegroundColor Cyan
Write-Host "Environment: $Environment" -ForegroundColor Cyan
Write-Host "Project Root: $projectRoot" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Determine compose file
$composeFile = switch ($Environment) {
    'dev' { 'docker/docker-compose.dev.yml' }
    'test' { 'docker/docker-compose.test.yml' }
    default { 'docker/docker-compose.yml' }
}

# Verify compose file exists
if (-not (Test-Path $composeFile)) {
    Write-Host "Error: Compose file not found: $composeFile" -ForegroundColor Red
    exit 1
}

# Clean up if requested
if ($Clean) {
    Write-Host "Cleaning up existing containers and images..." -ForegroundColor Yellow
    docker-compose -f $composeFile down -v --remove-orphans 2>$null
    docker system prune -af 2>$null
    Write-Host "Cleanup completed." -ForegroundColor Green
    Write-Host ""
}

# Build and start
if (-not $NoBuild) {
    Write-Host "Building Docker image..." -ForegroundColor Yellow
    docker-compose -f $composeFile build --no-cache
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Build failed!" -ForegroundColor Red
        exit 1
    }
    
    Write-Host "Build completed successfully." -ForegroundColor Green
    Write-Host ""
}

Write-Host "Starting containers..." -ForegroundColor Yellow
docker-compose -f $composeFile up -d

if ($LASTEXITCODE -ne 0) {
    Write-Host "Failed to start containers!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Waiting for service to be healthy..." -ForegroundColor Yellow

$port = switch ($Environment) {
    'dev' { '5000' }
    'test' { '8080' }
    default { '8080' }
}

$maxAttempts = 30
$attempt = 0
$healthy = $false

while (-not $healthy -and $attempt -lt $maxAttempts) {
    $attempt++
    Write-Host "Attempt $attempt of $maxAttempts..." -ForegroundColor Gray
    
    try {
        $response = Invoke-WebRequest -Uri "http://localhost:$port/health" -TimeoutSec 2 -ErrorAction SilentlyContinue
        if ($response.StatusCode -eq 200) {
            $healthy = $true
        }
    }
    catch {
        Start-Sleep -Seconds 2
    }
}

Write-Host ""

if ($healthy) {
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "Deployment Successful!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Service is running at: http://localhost:$port" -ForegroundColor Cyan
    Write-Host "Swagger UI: http://localhost:$port" -ForegroundColor Cyan
    Write-Host "Health Check: http://localhost:$port/health" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Useful commands:" -ForegroundColor Yellow
    Write-Host "  View logs:        docker-compose -f $composeFile logs -f" -ForegroundColor Gray
    Write-Host "  Stop service:     docker-compose -f $composeFile down" -ForegroundColor Gray
    Write-Host "  Restart service:  docker-compose -f $composeFile restart" -ForegroundColor Gray
    Write-Host "  View status:      docker-compose -f $composeFile ps" -ForegroundColor Gray
    Write-Host ""
    
    # Show logs if requested
    if ($Logs) {
        Write-Host "Showing logs (Ctrl+C to exit)..." -ForegroundColor Yellow
        docker-compose -f $composeFile logs -f
    }
}
else {
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "Deployment Failed!" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "Service failed to become healthy after $maxAttempts attempts." -ForegroundColor Red
    Write-Host ""
    Write-Host "Showing container logs:" -ForegroundColor Yellow
    docker-compose -f $composeFile logs --tail=50
    
    Write-Host ""
    Write-Host "Container status:" -ForegroundColor Yellow
    docker-compose -f $composeFile ps
    
    exit 1
}