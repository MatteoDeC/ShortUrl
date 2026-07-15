#!/bin/bash

# ShortUrl Deployment Script
set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
GRAY='\033[0;37m'
NC='\033[0m' # No Color

# Default values
ENVIRONMENT="prod"
CLEAN=false
NO_BUILD=false
LOGS=false

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --env)
            ENVIRONMENT="$2"
            shift 2
            ;;
        --clean)
            CLEAN=true
            shift
            ;;
        --no-build)
            NO_BUILD=true
            shift
            ;;
        --logs)
            LOGS=true
            shift
            ;;
        *)
            echo "Unknown option: $1"
            echo "Usage: $0 [--env dev|prod|test] [--clean] [--no-build] [--logs]"
            exit 1
            ;;
    esac
done

echo -e "${CYAN}========================================"
echo -e "ShortUrl Deployment Script"
echo -e "Environment: $ENVIRONMENT"
echo -e "========================================${NC}"
echo ""

# Determine compose file
case $ENVIRONMENT in
    dev)
        COMPOSE_FILE="docker-compose.dev.yml"
        PORT=5000
        ;;
    test)
        COMPOSE_FILE="docker-compose.test.yml"
        PORT=8080
        ;;
    *)
        COMPOSE_FILE="docker-compose.yml"
        PORT=8080
        ;;
esac

# Clean up if requested
if [ "$CLEAN" = true ]; then
    echo -e "${YELLOW}Cleaning up existing containers and images...${NC}"
    docker-compose -f $COMPOSE_FILE down -v --remove-orphans || true
    docker system prune -af || true
    echo -e "${GREEN}Cleanup completed.${NC}"
    echo ""
fi

# Build and start
if [ "$NO_BUILD" = false ]; then
    echo -e "${YELLOW}Building Docker image...${NC}"
    docker-compose -f $COMPOSE_FILE build --no-cache
    
    if [ $? -ne 0 ]; then
        echo -e "${RED}Build failed!${NC}"
        exit 1
    fi
    
    echo -e "${GREEN}Build completed successfully.${NC}"
    echo ""
fi

echo -e "${YELLOW}Starting containers...${NC}"
docker-compose -f $COMPOSE_FILE up -d

if [ $? -ne 0 ]; then
    echo -e "${RED}Failed to start containers!${NC}"
    exit 1
fi

echo ""
echo -e "${YELLOW}Waiting for service to be healthy...${NC}"

MAX_ATTEMPTS=30
ATTEMPT=0
HEALTHY=false

while [ "$HEALTHY" = false ] && [ $ATTEMPT -lt $MAX_ATTEMPTS ]; do
    ATTEMPT=$((ATTEMPT + 1))
    echo -e "${GRAY}Attempt $ATTEMPT of $MAX_ATTEMPTS...${NC}"
    
    if curl -f http://localhost:$PORT/health >/dev/null 2>&1; then
        HEALTHY=true
    else
        sleep 2
    fi
done

echo ""

if [ "$HEALTHY" = true ]; then
    echo -e "${GREEN}========================================"
    echo -e "Deployment Successful!"
    echo -e "========================================${NC}"
    echo ""
    echo -e "${CYAN}Service is running at: http://localhost:$PORT${NC}"
    echo -e "${CYAN}Swagger UI: http://localhost:$PORT${NC}"
    echo -e "${CYAN}Health Check: http://localhost:$PORT/health${NC}"
    echo ""
    echo -e "${YELLOW}Useful commands:${NC}"
    echo -e "${GRAY}  View logs:        docker-compose -f $COMPOSE_FILE logs -f${NC}"
    echo -e "${GRAY}  Stop service:     docker-compose -f $COMPOSE_FILE down${NC}"
    echo -e "${GRAY}  Restart service:  docker-compose -f $COMPOSE_FILE restart${NC}"
    echo -e "${GRAY}  View status:      docker-compose -f $COMPOSE_FILE ps${NC}"
    echo ""
    
    # Show logs if requested
    if [ "$LOGS" = true ]; then
        echo -e "${YELLOW}Showing logs (Ctrl+C to exit)...${NC}"
        docker-compose -f $COMPOSE_FILE logs -f
    fi
else
    echo -e "${RED}========================================"
    echo -e "Deployment Failed!"
    echo -e "========================================${NC}"
    echo ""
    echo -e "${RED}Service failed to become healthy after $MAX_ATTEMPTS attempts.${NC}"
    echo ""
    echo -e "${YELLOW}Showing container logs:${NC}"
    docker-compose -f $COMPOSE_FILE logs --tail=50
    
    echo ""
    echo -e "${YELLOW}Container status:${NC}"
    docker-compose -f $COMPOSE_FILE ps
    
    exit 1
fi