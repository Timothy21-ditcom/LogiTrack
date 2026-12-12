# LOGITRACK
## Final Capstone Project Report — Activity 5

**Project:** LogiTrack Order Management System  
**Technology:** ASP.NET Core Web API (.NET 10)  
**Database:** SQLite  
**Data Access Technology:** Entity Framework Core 10  
**Authentication:** ASP.NET Core Identity and JSON Web Tokens (JWT)  
**Version Control:** Git and GitHub  
**Branch:** main

---

## 1. Executive Summary

LogiTrack is an order and inventory management system developed to support logistics operations across multiple fulfillment centres. The application provides a structured platform for managing inventory records, creating and retrieving customer orders, and controlling access to system resources through secure authentication and role-based authorization.

The project was developed using ASP.NET Core Web API with .NET 10, Entity Framework Core, SQLite, ASP.NET Core Identity, and JWT authentication.

The final development stage focused on ensuring data persistence, validating complete application workflows, strengthening access control, and confirming that the application operates reliably.

The final application builds successfully and its major functional workflows have been tested.

## 2. Project Objectives

The primary objectives of LogiTrack are to:

1. Provide an API for managing inventory items across fulfillment centres.
2. Enable the creation, retrieval, and deletion of customer orders.
3. Establish secure user registration and authentication.
4. Implement role-based access restrictions for sensitive operations.
5. Ensure that application data remains available after server restarts.
6. Improve data retrieval efficiency through caching and optimized database queries.
7. Validate application functionality, input handling, and access restrictions.

## 3. System Architecture

LogiTrack follows a layered Web API architecture.

### 3.1 Application Layer

The ASP.NET Core Web API serves as the primary application interface. It receives HTTP requests, processes business operations, enforces security requirements, and returns JSON responses.

### 3.2 Controller Layer

The application contains three principal controllers:

- **AuthController:** Handles user registration, login, password verification, and JWT generation.
- **InventoryController:** Handles inventory retrieval, creation, and deletion.
- **OrderController:** Handles order creation, retrieval, and deletion.

### 3.3 Data Access Layer

Entity Framework Core manages communication between the application and the SQLite database. It provides database querying, entity tracking, relationship management, and schema migrations.

### 3.4 Database Layer

SQLite provides relational data storage for user accounts, roles, inventory records, orders, and their relationships.

### 3.5 Caching Layer

The application uses ASP.NET Core `IMemoryCache` to temporarily store frequently accessed inventory data and reduce repeated database queries.

## 4. Technology Stack

| Technology | Purpose |
|---|---|
| C# | Application programming language |
| .NET 10 | Application framework |
| ASP.NET Core Web API | API development |
| Entity Framework Core 10 | Object-relational mapping |
| SQLite | Relational database |
| ASP.NET Core Identity | User and role management |
| JWT Bearer Authentication | Secure API authentication |
| IMemoryCache | Temporary data caching |
| Visual Studio Code | Development environment |
| Git | Source control |
| GitHub | Remote source-code repository |
| PowerShell | API testing and project management |

## 5. Database Design and Persistence

The application uses Entity Framework Core with SQLite to maintain persistent application data.

The principal domain entities include:

- **ApplicationUser:** Represents registered application users.
- **InventoryItem:** Stores inventory information, including item name, quantity, and warehouse location.
- **Order:** Stores customer order information and order dates.
- **OrderInventoryItems:** Represents the many-to-many relationship between orders and inventory items.

ASP.NET Core Identity also maintains the supporting user, role, claims, and authentication tables.

### Persistence Implementation

Entity Framework Core migrations are used to manage database schema changes.

The application applies database migrations during startup, ensuring that the database schema is aligned with the application's current data model.

Database persistence was verified by restarting the application and retrieving previously stored inventory and order records.

The original inventory records and existing order data remained available after restart.

## 6. Authentication and Authorization

Security is implemented using ASP.NET Core Identity and JWT Bearer Authentication.

### 6.1 User Registration

The registration endpoint creates user accounts using the supplied full name, email address, and password.

Newly registered public users are automatically assigned the `User` role.

### 6.2 User Login

The login endpoint verifies user credentials and generates a signed JWT containing relevant user identity and role claims.

The token is subsequently used to authenticate requests to protected API endpoints.

### 6.3 Role-Based Access Control

The application implements two principal roles:

- **User:** Can access authorized inventory and order retrieval operations.
- **Manager:** Has additional permissions to perform restricted inventory and order management operations.

Sensitive operations are protected using authorization attributes.

### Security Validation

Testing confirmed that:

- User registration works successfully.
- User authentication returns a valid JWT.
- An authenticated User can retrieve inventory.
- A User attempting to create inventory receives HTTP 403 Forbidden.
- A User attempting to delete inventory receives HTTP 403 Forbidden.
- Manager authentication successfully identifies the Manager role.
- Manager-authorized inventory operations execute successfully.

## 7. Performance Optimization

The application incorporates caching and Entity Framework Core query optimization.

### 7.1 Inventory Caching

`IMemoryCache` stores frequently requested inventory data for 30 seconds.

When inventory is requested, the controller first checks whether the inventory list is available in the cache.

If the cached data is unavailable, the application retrieves the records from SQLite and stores them temporarily.

### 7.2 Cache Invalidation

To prevent outdated inventory information from being returned, the application removes the cached inventory list after successful inventory creation or deletion.

This ensures that subsequent retrieval requests obtain updated information.

### 7.3 Entity Framework Core Query Optimization

Read operations use `AsNoTracking()` where entity tracking is unnecessary.

Order retrieval operations also use projection into response DTOs, selecting only the fields required by the API response.

These approaches reduce unnecessary entity tracking and limit the amount of data retrieved from the database.

## 8. API Endpoints

The application exposes the following principal endpoints:

| HTTP Method | Endpoint | Purpose |
|---|---|---|
| POST | `/api/auth/register` | Register a new user |
| POST | `/api/auth/login` | Authenticate a user |
| GET | `/api/inventory` | Retrieve inventory |
| POST | `/api/inventory` | Create inventory item |
| DELETE | `/api/inventory/{id}` | Delete inventory item |
| GET | `/api/orders` | Retrieve all orders |
| GET | `/api/orders/{id}` | Retrieve a specific order |
| POST | `/api/orders` | Create a customer order |
| DELETE | `/api/orders/{id}` | Delete an order |

Protected endpoints require a valid JWT Bearer token and the appropriate role where applicable.

## 9. Testing and Validation

The application underwent functional testing using PowerShell HTTP requests.

The following results were obtained:

| Test scenario | Expected result | Actual result |
|---|---|---|
| User registration | Successful registration | Passed |
| User login | Successful authentication | Passed |
| Manager login | Manager authentication | Passed |
| Retrieve inventory as User | HTTP 200 | Passed |
| Create inventory as User | HTTP 403 | Passed |
| Delete inventory as User | HTTP 403 | Passed |
| Create inventory as Manager | Successful creation | Passed |
| Create customer order | Successful creation | Passed |
| Retrieve order by ID | Correct order information | Passed |
| Submit order with nonexistent inventory ID | HTTP 400 | Passed |
| Delete temporary test order | Successful deletion | Passed |
| Delete temporary inventory item | Successful deletion | Passed |
| Verify inventory after deletion | Updated inventory returned | Passed |
| Retrieve persisted data after restart | Previously saved records available | Passed |
| Final application build | Successful compilation | Passed |

### 9.1 Cache Validation

Cache refresh was verified following inventory creation and deletion.

After deleting the temporary test inventory item, the next inventory retrieval returned the three original inventory records without the deleted item.

### 9.2 Final Build Validation

The final build was executed using:

`dotnet build`

The result was:

- Build succeeded.
- 0 warnings.
- 0 errors.

This confirmed that the application source code compiled successfully.

## 10. Project Structure

The application is organized into logical folders to improve maintainability.

| Folder/File | Responsibility |
|---|---|
| `Controllers/` | API controllers |
| `Data/` | Entity Framework database context |
| `Models/` | Application data models |
| `DTOs/` | Request and response objects |
| `Migrations/` | Database migration files |
| `Properties/` | Application launch settings |
| `Program.cs` | Application configuration and service registration |
| `appsettings.json` | Application configuration |

## 11. Version Control and Project Management

Git was used to track source-code changes throughout development.

The project is maintained in a GitHub repository on the `main` branch.

The development history includes commits covering:

1. Initial project setup and Entity Framework integration.
2. Inventory and order API endpoints.
3. Identity and JWT authentication.
4. Caching and query optimization.

The repository was synchronized with the remote GitHub branch following the Activity 4 implementation.

## 12. Conclusion

The LogiTrack project delivers a functional logistics inventory and order management API with persistent database storage, secure authentication, role-based authorization, and performance-oriented data access techniques.

The application supports essential inventory and order management operations while maintaining appropriate restrictions on sensitive actions.

The implementation of SQLite persistence ensures that application data survives server restarts. Identity and JWT provide a structured security mechanism, while memory caching and optimized Entity Framework Core queries improve the efficiency of data retrieval.

Functional testing confirmed that the principal application workflows operate as intended, including user authentication, restricted access, order processing, inventory management, cache invalidation, and database persistence.

The final application also passed its .NET build validation.

**LogiTrack successfully demonstrates the design and implementation of a secure, persistent, and maintainable logistics management Web API.**

---

**End of Report**

**Project:** LogiTrack  
**Framework:** ASP.NET Core Web API — .NET 10  
**Database:** SQLite  
**Final Build Status:** Successful