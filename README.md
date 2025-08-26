### UserManagementAPI
Minimal and secure ASP.NET Core Web API for internal user management.  

### Features
 RESTful endpoints for user creation, retrieval, update, and deletion
- Authentication middleware (token-based)
- Centralized error handling with consistent JSON responses
- Logging middleware for HTTP method, request path, and response status
- In-memory data store with optional caching
- Swagger UI for interactive API documentation

### Authentication
All endpoints (except Swagger and root) require a valid token in the Authorization header:
Authorization: Bearer my-secure-token
You can configure the token value in Program.cs.

### Installation
1. Clone the repository
2. Open the project in Visual Studio or VS Code
3. Run the API by typing in the terminal "dotnet run"
4. Access Swagger UI at : https://localhost:{port}/swagger

### Notes
This project uses a static token for simplicity. For production, consider implementing JWT authentication.
Data is stored in-memory and resets on each run. For persistence integrate a database.
