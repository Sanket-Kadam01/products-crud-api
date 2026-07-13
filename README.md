# Products CRUD Web API Solution

This repository contains a RESTful backend API solution for managing Products and nested child Items, designed according to Clean Architecture guidelines and Industry Best Practices.

---

## Technical Architecture

The solution is divided into four main layers under `src/` to isolate concerns and decouple business logic from external frameworks:

1.  **Domain (`src/Domain/`)**:
    *   Contains core business entities (`Product.cs`, `Item.cs`, `User.cs`, `RefreshToken.cs`).
    *   Defines custom domain exception types (`NotFoundException.cs`, `ValidationException.cs`) ensuring no dependencies on external framework libraries.
2.  **Application (`src/Application/`)**:
    *   Defines interfaces for service and repository abstractions (`IProductService`, `IProductRepository`, `IUnitOfWork`, `IIdentityService`).
    *   Houses service implementations containing business logic, auto-mapping, and audit configurations.
    *   Encapsulates data validation using **FluentValidation** schemas.
    *   Defines Data Transfer Objects (DTOs) for requests and responses.
3.  **Infrastructure (`src/Infrastructure/`)**:
    *   Implements data access components using **Entity Framework Core** mapped to Microsoft SQL Server.
    *   Encapsulates transactions using the **Repository and Unit of Work** patterns.
    *   Implements secure user registration, login, and refresh token rotation logic under `Identity/`.
4.  **API (`src/API/`)**:
    *   Exposes Restful controller endpoints mapped to HTTP methods and dynamically versioned under `api/v1.0/` using the official `Asp.Versioning` package.
    *   Integrates **Serilog** for structured logging (outputting logs to console and rolling daily files).
    *   Enforces global request error handling via custom exception mapping middleware.
    *   Applies a cross-cutting **ValidationActionFilter** to intercept requests and run validation checks automatically before execution.
    *   Exposes self-documenting XML-annotated Swagger UI endpoints.

---

## Authentication Flow (JWT + Refresh Token Rotation)

The API secures resources using a stateless JWT Bearer token strategy:

```mermaid
sequenceDiagram
    autonumber
    Client->>API: POST /api/v1.0/auth/login (Username & Password)
    API-->>Client: Returns AccessToken (Expires: 15m) & RefreshToken (Expires: 7d)
    Note over Client,API: Client requests protected resource using Bearer AccessToken
    Client->>API: GET /api/v1.0/products (Headers: Authorization: Bearer <AccessToken>)
    API-->>Client: Returns 200 OK (Product List)
    Note over Client,API: AccessToken expires (Returns 401 Unauthorized)
    Client->>API: POST /api/v1.0/auth/refresh (Body: { refreshToken })
    Note over API: API validates token, revokes old token (Rotation), generates new pair
    API-->>Client: Returns New AccessToken & New RefreshToken
```

*   **Security Policy**: Refresh tokens are single-use. The rotation mechanism immediately revokes used tokens to prevent token replay attacks. Reusing a revoked refresh token results in a validation error.
*   **Audit Fields**: The auditing properties (`CreatedBy` and `ModifiedBy`) are automatically extracted from the authenticated user's JWT claims and saved, avoiding payload duplication and preventing spoofing.

---

## Setup & Running Instructions

### Local Kestrel Server (Development)

#### Prerequisites
- .NET 8 SDK
- LocalDB or SQL Server Local database instance

#### Commands
1.  Verify the database connection string in `src/API/appsettings.json` under `ConnectionStrings.DefaultConnection`.
2.  Apply migrations and update database schema:
    ```bash
    dotnet ef database update --project src/Infrastructure --startup-project src/API
    ```
3.  Run the API application:
    ```bash
    dotnet run --project src/API
    ```
4.  Open the Swagger UI documentation in your web browser:
    ```
    http://localhost:5220/swagger/index.html
    ```

---

## API Endpoints Summary

### Authentication API (`api/v1.0/auth`)
- `POST /api/v1.0/auth/register` - Registers a new user account.
- `POST /api/v1.0/auth/login` - Authenticates user credentials and returns tokens.
- `POST /api/v1.0/auth/refresh` - Rotates refresh tokens to issue new credentials.

### Products API (`api/v1.0/products`)
- `GET /api/v1.0/products` - Returns a paginated list of products (Requires `Admin` or `User` role).
- `GET /api/v1.0/products/{id}` - Gets specific product details (Requires `Admin` or `User` role).
- `GET /api/v1.0/products/{id}/items` - Returns child items belonging to a product (Requires `Admin` or `User` role).
- `POST /api/v1.0/products` - Creates a new product with optional items (Requires `Admin` role).
- `PUT /api/v1.0/products/{id}` - Updates a product and synchronizes child items (Requires `Admin` role).
- `DELETE /api/v1.0/products/{id}` - Cascades and deletes a product with all items (Requires `Admin` role).

---

## Containerization & Environment Setup (Docker Compose)

The application includes complete configuration to orchestrate both SQL Server and the API inside Docker containers.

### Prerequisites
- Docker Desktop installed and running.

### Commands
1. Run the containerized stack in detached mode:
   ```bash
   docker-compose up --build -d
   ```
2. The database will initialize, check for relational migrations, and start up. The Web API binds to port `5220`.
3. Open Swagger UI at:
   ```
   http://localhost:5220/swagger/index.html
   ```
4. Tear down the stack:
   ```bash
   docker-compose down
   ```

---

## Deployment Procedures (High Level)

To deploy the solution to a production environment (such as Azure Container Apps, AWS ECS, or Kubernetes):

### 1. Build Production Images
Build and tag the production container image for the API:
```bash
docker build -t products-crud-api:latest -f src/API/Dockerfile .
```
Push the tagged image to a secure container registry (e.g. Azure Container Registry, AWS ECR, or Docker Hub).

### 2. Configure Production Environment Secrets
Set production environment variables to override development defaults:
- `ConnectionStrings__DefaultConnection`: Production SQL Server connection string.
- `Jwt__Key`: Secure random 256-bit signing key (HMAC-SHA256).
- `Jwt__Issuer`: Production Issuer domain name.
- `Jwt__Audience`: Production Audience domain name.

### 3. Deploy Stack
- Deploy database instances (such as Azure SQL Database or AWS RDS SQL Server) with firewalls restricting access to the API container subnet.
- Run the Web API container instances, configure SSL/TLS (HTTPS) at the ingress load balancer, and enable HSTS policies for security compliance.