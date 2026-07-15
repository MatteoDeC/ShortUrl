.PHONY: help build run test clean docker-build docker-run docker-stop docker-logs deploy-dev deploy-prod

help:
	@echo "ShortUrl - Available Commands"
	@echo "=============================="
	@echo "Development:"
	@echo "  make build        - Build the solution"
	@echo "  make run          - Run the API locally"
	@echo "  make test         - Run all tests"
	@echo "  make test-unit    - Run unit tests"
	@echo "  make test-integration - Run integration tests"
	@echo "  make clean        - Clean build artifacts"
	@echo ""
	@echo "Docker:"
	@echo "  make docker-build - Build Docker image"
	@echo "  make docker-run   - Run Docker container"
	@echo "  make docker-stop  - Stop Docker container"
	@echo "  make docker-logs  - View Docker logs"
	@echo "  make docker-clean - Remove containers and images"
	@echo ""
	@echo "Deployment:"
	@echo "  make deploy-dev   - Deploy development environment"
	@echo "  make deploy-prod  - Deploy production environment"
	@echo "  make deploy-clean - Clean and deploy production"

build:
	dotnet restore
	dotnet build --configuration Release --no-restore

run:
	dotnet run --project src/ShortUrl.Api/ShortUrl.Api.csproj

test:
	dotnet test --configuration Release --no-build

test-unit:
	dotnet test tests/ShortUrl.UnitTests/ShortUrl.UnitTests.csproj --configuration Release

test-integration:
	dotnet test tests/ShortUrl.IntegrationTests/ShortUrl.IntegrationTests.csproj --configuration Release

clean:
	dotnet clean
	rm -rf **/bin **/obj

docker-build:
	docker-compose build

docker-run:
	docker-compose up -d
	@echo "Service starting at http://localhost:8080"

docker-stop:
	docker-compose down

docker-logs:
	docker-compose logs -f

docker-clean:
	docker-compose down -v
	docker system prune -af

deploy-dev:
	docker-compose -f docker-compose.dev.yml up -d --build

deploy-prod:
	docker-compose up -d --build

deploy-clean:
	docker-compose down -v
	docker-compose build --no-cache
	docker-compose up -d