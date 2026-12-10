# Fancy Smart Parking (FSP) – SEP3

All three applications talk to the system through the **C# API Gateway**. The gateway forwards each
request to the Java backend that owns the data, and the backends read and write PostgreSQL.

```
Driver desktop app (JavaFX) ──REST + gRPC──►                ──REST──► driver-service (Java, :9091) ──► PostgreSQL
Staff mobile app (Android)  ──REST────────►  API Gateway    ──REST──► staff backend  (Java, :9090) ──► PostgreSQL
Admin website (Blazor)      ──REST────────►  (C#)           ──REST──► driver-service /api/admin   ──► PostgreSQL
                                             REST :5266, gRPC :5267
```

**Network technologies:** REST for all apps and between the gateway and the backends, and **gRPC** for the
driver notifications (desktop app ↔ gateway, contract [`proto/notifications.proto`](proto/notifications.proto)):
`GetNotifications` returns the list, `WatchNotifications` is a server stream that pushes every new notification
(reservation confirmed, time running out, cancelled) to the app while the notifications screen is open.

| Component | Folder | Port |
|---|---|---|
| API Gateway (C#) | `ApiGateway/` | 5266 (REST), 5267 (gRPC) |
| driver-service (Java, Spring Boot) – drivers, reservations, payments, notifications, admin data | `driver-service/` | 9091 |
| staff backend (Java, Spring Boot) – staff login, plate check, illegal parking reports | `src/main/java/fsp/parkingApplication` | 9090 |
| Driver desktop app (JavaFX) | `src/main/java/fsp/driverFrontend` | – |
| Staff mobile app (Android) | repo `Chreld/FSP_StaffApp` | – |
| Admin website (Blazor) | repo `wenshi-cai/Adminstration-web` | – |

## Before the first start

1. Run [`database/migrations/001_admin_columns.sql`](database/migrations/001_admin_columns.sql) once in the
   Supabase SQL editor. It only adds columns (`users.is_active`, `parking_spots.is_accessible`, …) and is
   safe to run twice. The driver-service needs these columns.
2. The database password is **not** in git. Set the environment variable `DB_PASSWORD` for both Java
   backends (IntelliJ: *Run configuration → Environment variables*: `DB_PASSWORD=...`).

For a local test database instead of Supabase:

```bash
createdb fsp
psql -d fsp -f database/schema.sql -f database/seed.sql
```

and start the Java backends with
`SPRING_DATASOURCE_URL=jdbc:postgresql://localhost:5432/fsp?stringtype=unspecified`,
`SPRING_DATASOURCE_USERNAME=postgres`, `DB_PASSWORD=<your local password>`.
Test accounts in `seed.sql`: `admin@fsp.dk / admin123`, `staff@fsp.dk / staff123`, `driver@fsp.dk / driver123`.

## Start order

1. **driver-service**: `cd driver-service` → `./mvnw spring-boot:run` (or run `DriverServiceApplication` in IntelliJ)
2. **staff backend**: run `fsp.parkingApplication.ParkingApplication` in IntelliJ
3. **API Gateway**: `cd ApiGateway/ApiGateway` → `dotnet run --launch-profile http` (Swagger: http://localhost:5266/swagger)
4. **Apps**: driver desktop (`fsp.driverFrontend.DriverApp`), staff Android app, admin website.

## Gateway routes

### Driver desktop app → `/api/driver/...` → driver-service

| Route | Forwarded to |
|---|---|
| `POST /api/driver/login` | `POST /api/login` (roles DRIVER and STAFF) |
| `POST /api/driver/register` | `POST /api/drivers/register` |
| `GET /api/driver/facilities?lat=&lng=` | `GET /api/facilities` |
| `GET /api/driver/facilities/{id}/spots?status=AVAILABLE` | `GET /api/facilities/{id}/spots` |
| `POST /api/driver/reservations` | `POST /api/reservations` |
| `GET /api/driver/{driverId}/reservations` | `GET /api/drivers/{id}/reservations` |
| `PUT /api/driver/reservations/{id}/cancel` | `PUT /api/reservations/{id}/cancel` |
| `POST /api/driver/payments` | `POST /api/payments` |
| `GET /api/driver/payments/{id}/receipt` | `GET /api/payments/{id}/receipt` |
| gRPC `DriverNotifications` on port 5267 | `GET /api/drivers/{id}/notifications` (polled every 3 s for the stream) |

(also: profile, vehicles, single facility, reservation details, time left, payment methods)

### Staff mobile app → `/api/staff/...` → staff backend

| Route | Forwarded to |
|---|---|
| `POST /api/staff/login` | `POST /api/staff-login` (role STAFF only) |
| `GET /api/staff/parking-spots/{spotNumber}` | `GET /api/parking-spots/{spot}` |
| `POST /api/staff/report` | `POST /api/parking-spots/report` |

### Admin website → `/api/...` → driver-service `/api/admin/...`

The routes and JSON match the website's `AdminApi`; the gateway converts to the backend format.

| Route | Forwarded to |
|---|---|
| `GET /api/users`, `PATCH /api/users/{id}/status` | `/api/admin/users` |
| `GET/POST/PUT /api/prices` (`DELETE` → 409) | `/api/admin/facilities` (price = hourly rate of a facility) |
| `GET/POST/PUT/DELETE /api/parking-spots` | `/api/admin/spots` |
| `GET/POST /api/admin/facilities` | `/api/admin/facilities` |
| `POST /api/admin/login` | `/api/admin/login` (role ADMIN only) |

Errors from the backends (e.g. `409 Spot is not available`) are passed on unchanged as JSON with a
`message`. If a backend is not running, the gateway answers `503` with a readable message.
