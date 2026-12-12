# Fancy Smart Parking (FSP) – SEP3

Distributed parking system built as a **3-tier architecture** (as approved in the C2 / architecture diagrams).

```
 Presentation tier            Application tier                     Data tier
 ─────────────────            ────────────────                     ─────────
 Driver desktop (JavaFX) ─┐
 Driver mobile (Android) ─┼─REST─► Parking application server ─┐
 Staff mobile (Android)  ─┘        (Java, Spring Boot, :9090)  ├─gRPC─► Data Service ──SQL──► PostgreSQL
                                                               │        (C#, .NET, :5100)
 Admin website (Blazor) ───REST─► Admin backend ───────────────┘
                                  (C#, ASP.NET Core, :5200)
```

* **Java + C#**: the application server is Java, the Data Service and the Admin backend are C#.
* **Server-to-server communication**: both application-tier servers call the Data Service.
* **Two network technologies**: REST (clients → servers) and gRPC (servers → Data Service).
* **Only the Data Service talks to the database.** The Java server and the Admin backend have no
  database connection; they read and write data through the gRPC contract
  [`proto/parking_data.proto`](proto/parking_data.proto).

## Repository layout

| Folder | Tier | What it is |
|---|---|---|
| `proto/` | – | gRPC contract shared by Java and C# |
| `DataService/` | data | C# gRPC server, plain SQL with Npgsql, owns all transactions |
| `AdminBackend/` | application | C# REST API for the admin website, gRPC client of the Data Service |
| `driver-service/` | application | Java Parking application server (driver + staff use cases), gRPC client |
| `src/` (root Maven project) | presentation | JavaFX driver desktop app, REST client of the Java server |
| `database/` | data | `schema.sql` (full schema), `seed.sql` (local test data), `migrations/` |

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

### 4. Admin backend (C#, port 5200, REST)

```bash
cd AdminBackend
dotnet run
```

Swagger UI: http://localhost:5200/swagger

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
