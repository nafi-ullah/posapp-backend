# POS Application - Docker Setup

This document provides instructions for running the POS application using Docker.

## Prerequisites

- Docker installed on your system
- Docker Compose installed on your system

## Quick Start

### Option 1: Using Docker Compose (Recommended)

1. **Build and run the application:**
   ```bash
   docker-compose up --build
   ```

2. **Access the application:**
   - Swagger UI: http://localhost:5000/swagger
   - API Base URL: http://localhost:5000/api

3. **Stop the application:**
   ```bash
   docker-compose down
   ```

### Option 2: Using Docker directly

1. **Build the Docker image:**
   ```bash
   docker build -t posapp .
   ```

2. **Run the container:**
   ```bash
   docker run -d -p 5000:80 -p 5001:443 --name posapp-container posapp
   ```

3. **Access the application:**
   - Swagger UI: http://localhost:5000/swagger
   - API Base URL: http://localhost:5000/api

4. **Stop and remove the container:**
   ```bash
   docker stop posapp-container
   docker rm posapp-container
   ```

## Default Credentials

The application automatically creates an admin user with the following credentials:
- **Username:** admin
- **Password:** admin123

## Database

- The application uses SQLite database stored in `pos.db`
- In Docker, the database is persisted using a named volume (`pos_data`)
- The database is automatically migrated and seeded when the application starts

## Environment Variables

The following environment variables can be configured:

- `ASPNETCORE_ENVIRONMENT`: Set to `Development`, `Staging`, or `Production` (default: `Development`)
- `ASPNETCORE_URLS`: URLs to bind to (default: `http://+:80;https://+:443`)

## API Endpoints

Once the application is running, you can access the following main endpoints:

- **Authentication:** `POST /api/auth/login`
- **Products:** `GET /api/products`, `POST /api/products`, etc.
- **Sales:** `GET /api/sales`, `POST /api/sales`, etc.
- **Batches:** `GET /api/batches`, `POST /api/batches`, etc.
- **Users:** `GET /api/users`, `POST /api/users`, etc.

## Troubleshooting

### Port Already in Use
If ports 5000 or 5001 are already in use, you can modify the `docker-compose.yml` file to use different ports:

```yaml
ports:
  - "8080:80"  # Change 5000 to 8080
  - "8443:443" # Change 5001 to 8443
```

### Database Issues
If you encounter database issues, you can remove the volume and start fresh:

```bash
docker-compose down -v
docker-compose up --build
```

### View Logs
To view application logs:

```bash
# Using docker-compose
docker-compose logs -f

# Using docker
docker logs -f posapp-container
```

## Development

For development purposes, you can also run the application locally without Docker:

```bash
dotnet restore
dotnet run
```

The application will be available at:
- http://localhost:5082 (HTTP)
- https://localhost:7272 (HTTPS) 