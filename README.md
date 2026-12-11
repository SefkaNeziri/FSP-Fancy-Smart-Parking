# Fancy Smart Parking (FSP) – SEP3

Distributed parking system built as a **3-tier architecture** (as approved in the C2 / architecture diagrams).

```
 Presentation tier            Application tier                              Data tier
 ─────────────────            ────────────────                              ─────────
 Admin website (Blazor) ──REST─► Admin backend service ──SQL──► Admin database (PostgreSQL, fsp_admin)
                                 (C#, ASP.NET Core, :5266)
                                        │ gRPC (proto/parking_admin.proto)
                                        ▼
 Driver desktop (JavaFX) ─┐
 Driver mobile (Android) ─┼─REST─► Parking application server ──gRPC──► Data service ──SQL──► Parking Facility DB
 Staff mobile (Android)  ─┘        (Java, Spring Boot,                  (C#, .NET, :5100)     (PostgreSQL, fsp)
                                    REST :9090, gRPC :9095)        (proto/parking_data.proto)
```

This is exactly the architecture diagram AD_2: there is no API gateway.

* **Java + C#**: the application server is Java, the Data Service and the Admin backend are C#.
* **Server-to-server communication**: Admin backend → Parking application server (gRPC,
  [`proto/parking_admin.proto`](proto/parking_admin.proto)) and Parking application server → Data service
  (gRPC, [`proto/parking_data.proto`](proto/parking_data.proto)).
* **Two network technologies**: REST (clients → servers) and gRPC (server → server).
* **Two databases.** Only the Data service talks to the Parking Facility Database. The Admin backend
  has its own Admin database (admin accounts for the website login + a log of every admin change);
  parking data it shows (users, prices, spots) always comes from the Java server.

## Repository layout

| Folder | Tier | What it is |
|---|---|---|
| `proto/` | – | gRPC contract shared by Java and C# |
| `DataService/` | data | C# gRPC server, plain SQL with Npgsql, owns all transactions |
| `AdminBackend/` | application | C# REST API for the admin website, gRPC client of the Java server, owns the Admin database |
| `driver-service/` | application | Java Parking application server: REST for driver + staff apps, gRPC server for the Admin backend (`admin/`), gRPC client of the Data service |
| `src/` (root Maven project) | presentation | JavaFX driver desktop app, REST client of the Java server |
| `database/` | data | `schema.sql` (full schema), `seed.sql` (local test data), `migrations/`, `admin_schema.sql` (Admin database) |

Repositories of the other clients: staff app `Chreld/FSP_StaffApp`, driver mobile app
`SefkaNeziri/DriverApp`, admin website `wenshi-cai/Adminstration-web`.

## How to run

Start the tiers from the bottom up: database → Data Service → servers → clients.

### 1. Database

**Shared Supabase database:** run [`database/migrations/001_three_tier.sql`](database/migrations/001_three_tier.sql)
once in the Supabase SQL editor (it only adds columns, it is safe to run twice).

**Or a local PostgreSQL** (for testing on your own machine):

```bash
createdb fsp
psql -d fsp -f database/schema.sql -f database/seed.sql
```

Test accounts in `seed.sql`: `admin@fsp.dk / admin123`, `staff@fsp.dk / staff123`, `driver@fsp.dk / driver123`.

### 2. Data Service (C#, port 5100, gRPC)

The connection string is **not** stored in git. For a local database the default in
`DataService/appsettings.json` works. For Supabase, set it once with user secrets:

```bash
cd DataService
dotnet user-secrets set "ConnectionStrings:Parking" "Host=aws-1-eu-central-1.pooler.supabase.com;Port=5432;Database=postgres;Username=<user>;Password=<password>;SSL Mode=Require"
dotnet run
```

(or set the environment variable `ConnectionStrings__Parking`).

### 3. Parking application server (Java, port 9090, REST)

```bash
cd driver-service
./mvnw spring-boot:run
```

Swagger UI: http://localhost:9090/swagger-ui.html

The same process also starts the gRPC server for the Admin backend on port **9095** (`admin.grpc.port`).

### 4. Admin backend (C#, port 5266, REST)

```bash
cd AdminBackend
dotnet run
```

Needs the Java server (gRPC on port 9095, `ParkingServer:Address`) and the Admin database
(`ConnectionStrings:AdminDb`, default `Host=localhost;Database=fsp_admin;Username=postgres;Password=postgres`).
On start the Admin backend creates everything itself: the schema `admin`, its tables
(`admin_accounts`, `admin_audit_log`) and the first admin account (`admin@fsp.dk / admin123`).
On a local PostgreSQL it also creates the database `fsp_admin`.

**Supabase (one hosted database):** nothing to set up by hand. Point the Admin backend to the
Supabase database and it keeps its data in its own schema `admin`, separate from the parking tables:

```bash
cd AdminBackend
dotnet user-secrets set "ConnectionStrings:AdminDb" "Host=aws-1-eu-central-1.pooler.supabase.com;Port=5432;Database=postgres;Username=<user>;Password=<password>;SSL Mode=Require"
``` `GET /api/admin/audit-log` shows the admin changes.

Swagger UI: http://localhost:5266/swagger

### 5. Clients

* Driver desktop: `./mvnw javafx:run` in the repository root.
* Staff app / driver mobile app / admin website: see [TEAM_CHANGES.md](TEAM_CHANGES.md).

## Main design decisions

* **Transactions live in the Data Service.** Creating a reservation locks the spot
  (`UPDATE … WHERE current_status = 'AVAILABLE'`) and inserts the reservation in one database
  transaction, so two drivers can never book the same spot (NFR5). Cancelling (reservation + spot +
  refund), paying (payment + reservation status) and staff reports (report + spot status) work the
  same way.
* **Business rules live in the application tier.** Validation, price calculation, role checks and
  notifications are in the Java server (and in the Admin backend for admin rules).
* **Role-based login.** One login check (`AuthService`), each app allows its own roles:
  driver apps → `DRIVER`, `STAFF`; staff app → `STAFF`; admin website → `ADMIN`.
  A wrong role is answered like a wrong password. Deactivated accounts cannot log in.
* **Errors across tiers.** The Data Service answers with gRPC status codes (`NOT_FOUND`,
  `FAILED_PRECONDITION`, `UNAVAILABLE`, …); the servers turn them into HTTP status codes and
  readable messages for the apps (NFR4, NFR6). Every gRPC call has a deadline.
