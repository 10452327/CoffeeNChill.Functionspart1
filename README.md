# CoffeeNChill — Part 3 (CLDV6212 Cloud Development)

## Links & Deployment Overview
* **GitHub Repository:** `https://github.com/10452327/CoffeeNChill.Functionspart1/tree/main`
* **Production Gateway Swagger UI:** `http://20.87.208.98:5000/swagger/index.html`
* **Postman Collection:** `docs/CoffeeNChill_Part3.postman_collection.json` (`baseUrl` configured for `http://20.87.208.98:5000`)
* **Docker Hub Gateway Image:** `guzman70/coffeenchill-gateway:v3.0` (`https://hub.docker.com/r/guzman70/coffeenchill-gateway`)
* **Docker Hub Functions Image:** `guzman70/coffeenchill-functions:v1.0`
* **Video Demonstration (YouTube):** `https://youtu.be/8blugNcKy8c`

---

## Architecture & Components
* **ASP.NET Core Unified API Gateway (`CoffeeNChill.Gateway`):** Targets `.NET 10.0` (`net10.0`), exposes Swagger/OpenAPI documentation with XML comments (`GenerateDocumentationFile` enabled) and JWT Bearer (`Authorize`) configuration in all environments, and routes requests across Menu, Staff Documents, and Orders endpoints.
* **Global Exception-Handling Middleware (`Middleware/ExceptionHandlingMiddleware.cs`):** Catches validation (`ArgumentException`), not-found (`KeyNotFoundException`), unauthorized (`UnauthorizedAccessException`), and unhandled server exceptions, returning consistent JSON error responses (`status`, `error`, `message`, `timestamp`).
* **Authentication & Role-Based Access Control (`Controllers/AuthController.cs` & `DTOs/AuthDtos.cs`):**
  * Registers users into the `Users` Azure Table (`PartitionKey` = Role, `RowKey` = normalized Email) with `BCrypt.Net-Next` password hashing and `FullName` / `CreatedDate` properties.
  * Authenticates users via `POST /api/auth/login` and issues signed JWT Bearer tokens containing `ClaimTypes.Name`, `ClaimTypes.Email`, and `ClaimTypes.Role`.
  * Enforces `[AllowAnonymous]` on public read/order-queue endpoints and `[Authorize(Roles = "Admin,Staff")]` on protected menu management, staff document (`BlobContainerClient` on `staff-docs`), and order status endpoints.
* **Azure Functions & Storage (`Functions`, `CoffeeNChill.Functions.csproj`, Azurite):** Works alongside Azure Table, Blob, and Queue storage (or local Azurite in containerized runs) to back menu items, staff documents, and order queuing.
* **Containerization & CI/CD:**
  * Multi-stage `CoffeeNChill.Gateway/Dockerfile` building and publishing `.NET 10.0` on port `8080`.
  * Root `docker-compose.yml` orchestrating `azurite`, `coffeenchill-functions` (`guzman70/coffeenchill-functions:v1.0`), and `api-gateway` (`guzman70/coffeenchill-gateway:v3.0` mapped to `5000:8080`).
  * GitHub Actions workflow at `.github/workflows/deploy.yml` for automated build, test, Docker Hub image push, and remote VPS deployment.

---

## Setup & Deployment Instructions

### Pull Images & Run with Docker Compose
```bash
git clone [https://github.com/10452327/CoffeeNChill.Functionspart1.git](https://github.com/10452327/CoffeeNChill.Functionspart1.git)
cd CoffeeNChill.Functionspart1
docker compose pull
docker compose up -d
docker ps
