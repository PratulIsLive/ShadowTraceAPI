# ShadowTrace API

> **Where Clues Connect. A REST API for managing digital crime investigations.**

ShadowTrace API is a backend project built using ASP.NET Core and PostgreSQL. It provides APIs to manage investigation cases, suspects, evidence, case assignments and activity logs.

The project uses JWT authentication and role-based authorisation for Admin, Supervisor and Investigator users. It follows a layered structure with Controllers, Services, Repositories, DTOs and Entities.

## Tech Stack

- ASP.NET Core Web API
- C#
- PostgreSQL
- Entity Framework Core
- JWT Authentication
- BCrypt Password Hashing
- Docker
- Swagger / OpenAPI
- Supabase Storage

## Features

- User Registration and Login
- JWT Authentication
- Role-Based Authorisation
- Investigation Case Management
- Suspect Management
- Evidence Management and File Upload
- Private Evidence Storage using Supabase
- Case-Suspect Assignment
- Activity Logging
- Dashboard Statistics
- Search, Filtering, Sorting and Pagination
- Global Exception Handling
- PostgreSQL Integration

## Project Structure

```text
Controllers
Services
Repositories
Interfaces
DTOs
Entities
Enums
Middleware
Extensions
Data
Migrations
```

## Deployment

- **Backend:** Render
- **Database:** PostgreSQL
- **File Storage:** Supabase Storage
- **Swagger:** https://shadowtraceapi.onrender.com/swagger


## Author

**Pratul Kumar**

GitHub: https://github.com/PratulIsLive

## License

MIT License
