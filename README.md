# Product API Assessment

RESTful backend API for Product CRUD built with .NET 8, ASP.NET Core Web API, EF Core, SQL Server, JWT bearer authentication with refresh tokens, FluentValidation, Swagger/OpenAPI, Serilog, and xUnit tests.

## Architecture

- `src/ProductApi.Api`: controllers, middleware, authentication, API versioning, Swagger, HTTP composition root.
- `src/ProductApi.Application`: DTOs, validation, service interfaces, Product service use cases.
- `src/ProductApi.Domain`: Product and Item entities plus domain exceptions.
- `src/ProductApi.Infrastructure`: EF Core `ApplicationDbContext`, SQL Server mappings, repository, unit of work.
- `tests`: unit and integration tests using xUnit, Moq, and `WebApplicationFactory`.

## API Endpoints

- `GET /api/v1/products?pageNumber=1&pageSize=20&search=keyboard`
- `GET /api/v1/products/{id}`
- `POST /api/v1/products`
- `PUT /api/v1/products/{id}`
- `DELETE /api/v1/products/{id}`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/register`
- `POST /api/v1/auth/refresh`

Mutating Product endpoints require an Admin bearer token. Use the demo credentials in `appsettings.json` for local testing:

```json
{
  "userName": "admin",
  "password": "P@ssw0rd!"
}
```

You can also register a new account:

```json
{
  "userName": "new-admin",
  "password": "P@ssw0rd!",
  "role": "Admin"
}
```

For this assessment implementation, registered users are stored in memory. A production version should replace `IUserService` with ASP.NET Core Identity or a persistent user table.

## Database

The EF Core model maps to the requested tables:

```sql
CREATE TABLE [dbo].[Product]
(
    [Id] INT NOT NULL PRIMARY KEY IDENTITY (1,1),
    [ProductName] NVARCHAR(255) NOT NULL,
    [CreatedBy] NVARCHAR(100) NOT NULL,
    [CreatedOn] DATETIME NOT NULL,
    [ModifiedBy] NVARCHAR(100) NULL,
    [ModifiedOn] DATETIME NULL
);

CREATE TABLE [dbo].[Item]
(
    [Id] INT NOT NULL PRIMARY KEY IDENTITY (1,1),
    [ProductId] INT NOT NULL FOREIGN KEY REFERENCES Product(Id),
    [Quantity] INT NOT NULL
);
```

Indexes are configured on `Product.ProductName` and `Item.ProductId`. Development mode uses an in-memory database by default so the API can run without SQL Server; set `Database:UseInMemory` to `false` to use SQL Server.

## Run Locally

```powershell
docker compose up -d
& 'C:\Program Files\dotnet\dotnet.exe' run --project .\src\ProductApi.Api\ProductApi.Api.csproj
```

Swagger is available at `https://localhost:{port}/swagger` in development.

## Test

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' test .\tests\ProductApi.Application.Tests\ProductApi.Application.Tests.csproj
& 'C:\Program Files\dotnet\dotnet.exe' test .\tests\ProductApi.Api.Tests\ProductApi.Api.Tests.csproj
```

## Security And Performance Notes

- JWT access tokens are short lived; refresh tokens are rotated on refresh.
- Role-based authorization protects create, update, and delete operations.
- FluentValidation validates all write payloads.
- Global exception middleware returns `application/problem+json`.
- Security headers, HTTPS redirection, CORS, response compression, async EF Core access, pagination, and `AsNoTracking()` list queries are enabled.
