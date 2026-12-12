# PetShop — Pet Adoption Platform

A full-stack pet adoption platform. Pet owners list pets and publish posts, adopters browse and send adoption requests, and admins moderate users and posts. Adoption updates are pushed to users in real time.

| Layer | Stack |
|-------|-------|
| Backend | ASP.NET Core 8 Web API, Entity Framework Core 8, SQL Server, SignalR, JWT auth, BCrypt |
| Frontend | Next.js 16 (App Router, Turbopack), React 19, TypeScript, Tailwind CSS 4, Axios, `@microsoft/signalr` |
| Infra | Docker Compose (SQL Server 2022 + API) |

---

## Table of contents

1. [Features](#features)
2. [Repository layout](#repository-layout)
3. [Architecture](#architecture)
4. [Getting started](#getting-started)
5. [Configuration](#configuration)
6. [Authentication & authorization](#authentication--authorization)
7. [Domain model](#domain-model)
8. [Business rules](#business-rules)
9. [Real-time notifications](#real-time-notifications)
10. [API overview](#api-overview)
11. [Frontend pages](#frontend-pages)
12. [Database utilities](#database-utilities)
13. [Troubleshooting](#troubleshooting)

---

## Features

- **Accounts:** register as *Adopter* or *Pet Owner*, log in with a JWT, edit your profile, change your password. New accounts stay **pending** until an admin approves them.
- **Pets:** create, edit and delete pet listings with up to 10 images. Browse, search and filter pets by type, breed, location, age, gender and health status.
- **Posts:** community posts, optionally linked to one of your pets. Posts are **moderated**: an admin must approve them before they appear.
- **Adoption requests:** request a pet. The owner accepts or rejects; the requester can cancel. Accepting transfers ownership and marks the pet *Adopted*.
- **Favourites:** save pets and view them on a dedicated page.
- **Reviews:** rate (1–5) and review other users. You need to own at least one pet to leave a review.
- **Admin dashboard:** platform statistics, approve/reject/suspend/delete users, approve/reject/delete posts.
- **Real-time updates:** adoption request events and forced logout via SignalR.

---

## Repository layout

```
petshop/
├── Backend/                     ASP.NET Core solution (PetShop.sln)
│   ├── API/                     Controllers, SignalR hub, Program.cs, appsettings.json
│   │   ├── Controllers/         Admin, Adoption, Auth, Favourite, Pet, Post, Review, User
│   │   ├── Extensions/          ClaimsPrincipal helpers (current user id, admin check)
│   │   ├── Hubs/                AdoptionHub (/hubs/adoption)
│   │   └── Services/            AdoptionNotificationService (SignalR push)
│   ├── Application/             Business logic
│   │   ├── Services/            AuthService, PetService, PostService, AdoptionRequestService, ...
│   │   ├── DTO/                 Request models
│   │   ├── ViewModels/          Response models
│   │   └── Specification/       BaseSpecifications (specification pattern)
│   ├── Domain/                  Entities, enums, repository/service interfaces
│   ├── Infrastructure/          EF Core DbContext, repositories, local file storage
│   ├── scripts/                 PowerShell scripts to inspect the Docker database
│   ├── Dockerfile
│   └── docker-compose.yml
├── Frontend/                    Next.js app
│   ├── app/                     Routes (App Router) and page components
│   └── utils/                   Axios instance (adds the JWT), constants, query keys
├── API_ENDPOINTS.md             Endpoint reference and frontend usage
└── Json.json                    Sample API response
```

---

## Architecture

The backend follows a **Clean Architecture** split:

```
API  ──►  Application  ──►  Domain
 │             ▲
 └──►  Infrastructure ┘
```

- **Domain** has no dependencies. It holds the entities (`User`, `Pet`, `Post`, `AdoptionRequest`, `Favourite`, `Review`, `Admin`), the enums and the interfaces (`IPetRepository`, `IFileService`, `ISpecifications<T>`, ...).
- **Application** holds the business rules in services (validation, ownership checks, adoption workflow) and talks only to Domain interfaces.
- **Infrastructure** implements the interfaces: EF Core repositories over SQL Server, `LocalFileService` (stores uploads in `wwwroot/pets` and `wwwroot/posts`), and `SpecificationEvaluator`.
- **API** contains thin controllers, JWT authentication, CORS, Swagger and the SignalR hub.

The database schema is created automatically on startup with `EnsureCreated()`, retried up to 5 times while SQL Server starts. There are no EF migrations.

---

## Getting started

### Prerequisites

| Tool | Version |
|------|---------|
| .NET SDK | 8.0 or newer |
| Node.js | 20.9 or newer (required by Next.js 16) |
| Docker + Docker Compose | Any recent version (recommended for SQL Server) |
| SQL Server | Only if you don't use Docker (LocalDB on Windows works too) |

### Option A — Docker for backend + database (recommended)

```bash
cd Backend

# Optional: create the first admin account. Put this in Backend/.env (do NOT commit it)
cat > .env <<'EOF'
ADMIN_EMAIL=admin@example.com
ADMIN_PASSWORD=ChangeMe_123!
EOF

docker compose up --build
```

- API: <http://localhost:5000/api>
- Swagger UI: <http://localhost:5000/swagger>
- SQL Server: `localhost,1433` (user `sa`, password set in `docker-compose.yml`)

Uploaded images are kept in the `petimages` and `postimages` Docker volumes.

Then start the frontend:

```bash
cd Frontend
npm ci
npm run dev
```

Open <http://localhost:3000>.

### Option B — Run everything locally

1. **Database:** run SQL Server locally, or start only the database container:
   ```bash
   cd Backend && docker compose up db
   ```
2. **Backend:**
   ```bash
   cd Backend/API
   # Point to your database (the default in appsettings.json is Windows LocalDB)
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=PetShopDb;User Id=sa;Password=Your_Strong_Password_123!;TrustServerCertificate=True;MultipleActiveResultSets=true"
   dotnet user-secrets set "AdminSeed:Email" "admin@example.com"
   dotnet user-secrets set "AdminSeed:Password" "ChangeMe_123!"

   dotnet run --urls http://localhost:5000
   ```
   The frontend expects the API on **port 5000**.
3. **Frontend:**
   ```bash
   cd Frontend
   npm ci
   npm run dev
   ```

### First login

1. Log in with the admin account from `AdminSeed` / `ADMIN_EMAIL`.
2. Register a normal user in a second browser, then approve them in **Dashboard → Admin → Users**.
3. Pending users cannot log in until they are approved.

### Useful commands

| Where | Command | Purpose |
|-------|---------|---------|
| `Backend/` | `dotnet build PetShop.sln` | Build all backend projects |
| `Backend/API/` | `dotnet run` | Run the API |
| `Frontend/` | `npm run dev` | Dev server on port 3000 |
| `Frontend/` | `npm run build && npm start` | Production build and serve |
| `Frontend/` | `npm run lint` | ESLint |

---

## Configuration

### Backend (`Backend/API/appsettings.json`, environment variables or user-secrets)

| Key | Env variable | Description |
|-----|--------------|-------------|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt:Key` | `Jwt__Key` | **Required**, at least 32 characters. Used both to sign and to validate tokens. **Change it for any real deployment.** |
| `Jwt:Issuer` | `Jwt__Issuer` | Token issuer and audience (default `PetShop`) |
| `AdminSeed:Email` | `AdminSeed__Email` | Email of the admin created on first start (optional) |
| `AdminSeed:Password` | `AdminSeed__Password` | Password of that admin (optional) |
| `AdminSeed:FirstName` / `LastName` | `AdminSeed__FirstName` / `__LastName` | Optional display name |

If `AdminSeed:Email` or `AdminSeed:Password` is missing, no admin is created. An existing account with that email is never changed.

In Docker Compose, `ADMIN_EMAIL` and `ADMIN_PASSWORD` from `Backend/.env` are mapped to `AdminSeed__Email` and `AdminSeed__Password`.

### Frontend

- API base URL: `Frontend/utils/axios.ts` (`http://localhost:5000/api`)
- SignalR hub URL: `http://localhost:5000/hubs/adoption`, in `app/(layout)/TopNavBar.tsx` and `app/Dashboard/page.tsx`
- CORS: the backend allows `http://localhost:3000` and `https://localhost:3000` only. If you serve the frontend from another origin, add it in `Backend/API/Program.cs`.

---

## Authentication & authorization

- `POST /api/Auth/login` returns a JWT (valid for 24 hours). The frontend stores it in `localStorage` and the Axios interceptor sends it as `Authorization: Bearer <token>`.
- Token claims: user id (`sub` / `NameIdentifier`), email and role.
- SignalR sends the token in the `access_token` query string.

**Rules enforced by the API:**

| Action | Who |
|--------|-----|
| Any create / update / delete (pets, posts, reviews, favourites, adoptions) | Logged-in user. The acting user is **always taken from the token**; ids sent by the client (`userId`, `ownerId`, `reviewerId`, ...) are ignored. |
| Update / delete a pet, post or review | Its owner only |
| Accept / reject an adoption request | The pet owner (receiver) only |
| Cancel an adoption request | The requester (initiator) only |
| Any `/api/Adoption` endpoint | Logged-in users; `GET /Adoption/pending` is admin-only |
| Update a profile, clear favourites | The user themselves or an admin |
| Change password | The user themselves |
| `/api/admin/*`, user list/activate/deactivate/delete | Admin |
| Register | Anyone, but only as `PetOwner` (1) or `Adopter` (2). Admin accounts cannot be self-registered. |

---

## Domain model

| Entity | Key fields |
|--------|------------|
| `User` | Id, FirstName, LastName, Email, Password (BCrypt hash), Role, AccountStatus, CreatedAt, UpdatedAt |
| `Pet` | Id, Name, Type, Breed, Age, Gender, Location, HealthStatus, Description, Images[], Status, OwnerId |
| `Post` | Id, Title, Description, Content, ImageUrl, PetId (optional), UserId, IsActive, IsDeleted |
| `AdoptionRequest` | Id, PetId, InitiatorId, ReceiverId, Status, RequestDate, DecisionDate |
| `Favourite` | Id, UserId, PetId, CreatedAt |
| `Review` | Id, ReviewerId, RevieweeId, Rating (1–5), Content, CreatedAt, ModificationDate |

**Enums**

| Enum | Values (numeric order) |
|------|------------------------|
| `Role` | Admin (0), PetOwner (1), Adopter (2) |
| `AccountStatus` | Pending, Approved, Rejected, Suspended |
| `PetStatus` | Available, Adopted, PendingApproval |
| `AdoptionStatus` | Pending, Approved, Rejected, Cancelled |
| `Gender` | MALE, FEMALE, UNKNOWN |
| `HealthStatus` | VACCINATED, UNVACCINATED, SICK, HEALTHY, UNDER_TREATMENT |

---

## Business rules

- **Accounts:**
  - New accounts start as *Pending*.
  - Only *Approved* accounts can log in.
  - Passwords must be at least 6 characters.
- **Pets:**
  - Creating a pet requires 1 to 10 images (`.jpg`, `.jpeg`, `.png`, `.gif`, max 5 MB each).
  - A pet with pending adoption requests can't be deleted.
  - Updating images replaces all old images.
- **Posts:**
  - New posts are inactive until an admin approves them.
  - A pet can have only one active post.
  - You can only link posts to your own pets.
  - Deleting a post is a soft delete.
- **Adoption:**
  - You can't request your own pet.
  - The pet must be *Available*.
  - You can have only one pending request per pet.
  - Accepting a request transfers ownership to the requester and sets the pet to *Adopted*.
- **Favourites:** stored per pet. A pet can only be favourited once per user.
- **Reviews:**
  - The reviewer must own at least one pet.
  - You can't review yourself.
  - You can review each user once.
  - Ratings go from 1 to 5.

---

## Real-time notifications

Hub: `/hubs/adoption`. Connecting requires a JWT.

| Event | Sent to |
|-------|---------|
| `NewAdoptionRequest` | Pet owner when someone requests their pet |
| `RequestSent` | Requester, as confirmation |
| `RequestAccepted` / `RequestRejected` | Requester |
| `RequestProcessed` | Pet owner, after they accept or reject |
| `RequestCancelled` | Pet owner |
| `RequestUpdate` | Clients that joined the request group (`JoinRequestGroup(requestId)`) |
| `ForceLogout` | A user whose account is deactivated |

---

## API overview

Base URL: `http://localhost:5000/api`. See **[API_ENDPOINTS.md](API_ENDPOINTS.md)** for the full list and which frontend files call each endpoint. Swagger lists them all at `/swagger` in Development.

| Controller | Route prefix | Main endpoints |
|------------|--------------|----------------|
| Auth | `/Auth` | `register`, `login`, `{userId}/change-password`, `check-email` |
| User | `/User` | `{id}`, `{id}/profile`, `all`, `pending`, `role/{role}`, `{id}/activate`, `{id}/deactivate`, `DELETE {id}`, `count` |
| Pet | `/Pet` | `create`, `update/{id}`, `delete/{id}`, `{id}`, `all`, `available`, `owner/{ownerId}`, `search`, `type/{t}`, `breed/{b}`, `location/{l}`, `age-range` |
| Post | `/Post` | `create`, `update/{id}`, `delete/{id}`, `{id}`, `user/{userId}`, `pet/{petId}`, `all`, `active` |
| Adoption | `/Adoption` | `initiate`, `{id}/accept`, `{id}/reject`, `{id}/cancel`, `user/{id}/initiated`, `user/{id}/received`, `pending` |
| Favourite | `/Favourite` | `add`, `remove/{id}`, `check`, `user/{id}`, `user/{id}/detailed`, `pet/{id}/count`, `clear/{userId}` |
| Review | `/Review` | `create`, `update/{id}`, `delete/{id}`, `{id}`, `user/{id}/given`, `user/{id}/received` |
| Admin | `/admin` | `users/pending`, `users/{id}/approve`, `users/{id}/reject`, `users/{id}` (delete), `posts/pending`, `posts/{id}/approve`, `posts/{id}/reject`, `posts/{id}` (delete), `dashboard/stats` |

Pet and post create/update use `multipart/form-data` (images). Everything else uses JSON.

---

## Frontend pages

| Route | Description |
|-------|-------------|
| `/` | Landing page with featured pets |
| `/Pets` | Browse and filter pets with pagination |
| `/Pet/[id]` | Pet details, image carousel, adoption request button, incoming requests for the owner |
| `/Posts` | Community feed with favourites and author reviews |
| `/CreatePost` | Create a post, optionally linked to one of your pets |
| `/Favourites` | Your favourited pets |
| `/Profile` | Tabs: settings, my pets, my posts, adoptions, favourites, reviews, users (admin) |
| `/Dashboard` | Adoption activity with live SignalR log; admin tab for stats and moderation |
| `/Login`, `/Register` | Authentication |
| `/Users` | User activity |

---

## Database utilities

PowerShell scripts in `Backend/scripts/` connect to the SQL Server Docker container and print the tables:

```powershell
cd Backend/scripts
./database.ps1     # list tables and their rows
./databaseV2.ps1   # formatted inspector
./log_db.ps1       # log database contents
```

They use the `sa` password from `docker-compose.yml`. Update both if you change it.

---

## Troubleshooting

| Problem | Fix |
|---------|-----|
| `Jwt:Key must be configured...` on startup | Set `Jwt:Key` (32+ characters) in appsettings, an env variable or user-secrets |
| `Database initialization failed after multiple attempts` | SQL Server isn't reachable: check the connection string and that the `db` container is running |
| Login says *Account is Pending* | An admin must approve the account (Dashboard → Admin → Users) |
| No admin account | Set `AdminSeed:Email` / `AdminSeed:Password` (or `ADMIN_EMAIL` / `ADMIN_PASSWORD` for Docker) and restart, or promote a user in the database |
| CORS errors in the browser | Serve the frontend from `http://localhost:3000`, or add your origin in `Program.cs` |
| `401` / `403` on write actions | Log in again; the token expires after 24 hours |
| Images don't load | Check that the API serves `/pets/...` and `/posts/...` from `wwwroot` (Docker volumes `petimages` and `postimages`) |
