# 3-tier migration – what changed and what each app has to do

Branch: `feature/new-architecture` (repository `FSP-Fancy-Smart-Parking`), follows the architecture diagram AD_2.

The C# API Gateway is gone. The system now follows the approved 3-tier design:
clients → REST → application servers (Java / C# Admin backend) → gRPC → C# Data Service → PostgreSQL.
See [README.md](README.md) for the diagram and how to run everything.

## Before anything else (everyone)

* **Change the Supabase database password.** The old password was committed in
  `driver-service/src/main/resources/application.properties` and is still in the git history.
  The new code keeps no password in git (only the Data Service connects, using user secrets).
* Run `database/migrations/001_three_tier.sql` once in the Supabase SQL editor
  (adds `users.is_active`, `parking_spots.is_accessible`, the spot status `UNAVAILABLE`).

## REST API of the Parking application server (Java, `http://<host>:9090`)

| Use case | Method and path | Body / notes |
|---|---|---|
| Driver login (DRIVER, STAFF) | `POST /api/login` | `{email, password}` → profile with `driver.id`, `vehicles`, `activeReservations` |
| Register driver | `POST /api/drivers/register` | `{email, password, firstName, lastName, phoneNumber, licensePlate, countryCode, brand, model}` |
| Search facilities | `GET /api/facilities?lat=55.86&lng=9.85` | nearest first, with price and free spots |
| Spots of a facility | `GET /api/facilities/{id}/spots?status=AVAILABLE` | `status` optional |
| Reserve | `POST /api/reservations` | `{driverId, spotId, vehicleId, startTime, durationHours}`; 409 if the spot was just taken |
| My reservations | `GET /api/drivers/{id}/reservations` | |
| Cancel | `PUT /api/reservations/{id}/cancel` | frees the spot, refunds a paid reservation |
| Pay | `POST /api/payments` | `{reservationId, paymentMethod, cardNumber}` (16 digits = success, otherwise 402) |
| Receipt | `GET /api/payments/{id}/receipt` | |
| Notifications | `GET /api/drivers/{id}/notifications` | newest first |
| Staff login (STAFF only) | `POST /api/staff-login` | `{email, password}` → `"Login successful"` or 401 |
| Plate on a spot | `GET /api/parking-spots/{spotNumber}` | e.g. `"(DK) AB12345"`, empty if no active reservation, 404 if no such spot |
| Report illegal parking | `POST /api/parking-spots/report` | `{parkingSpot, licensePlate: "(DK) AB12345", note}` |

Errors are JSON with a readable `message`, e.g. `{"status":409,"message":"Spot is not available"}`.

## Christian – staff app (`FSP_StaffApp`) and staff backend

* **Android app: no change needed.** The Java server still runs on port **9090** with the same
  endpoints (`/api/staff-login`, `/api/parking-spots/{spot}`, `/api/parking-spots/report`), so
  `ApiConfig.BASE_URL` and the `adb reverse` setup keep working.
* **Your staff backend was moved** from the repository root (`fsp.parkingApplication`) into the
  Java application server, because the diagram has one Parking application server:
  * `driver-service/.../controller/StaffLoginController.java` (same URL and answers)
  * `driver-service/.../controller/ParkingSpotController.java` (same URLs)
  * `driver-service/.../service/StaffParkingServiceImpl.java` (same logic; the SQL is now done by
    the Data Service, so the class calls repositories instead of `JdbcTemplate`)
  * DTOs in `driver-service/.../dto/`, `PasswordHashGenerator` in `driver-service/.../config/`
* **Login with roles (your proposal):** `AuthService` checks email, password and role.
  The staff app accepts only `STAFF`; a driver account gets the same 401 as a wrong password.
  Staff accounts can also log in to the driver apps.
* Please review these files – you know the staff use cases best.

## Wenshi – admin website (`Adminstration-web`)

The admin website now has its own backend: `AdminBackend/` (C#, port **5200**). It talks to the
Java Parking application server over gRPC (server-to-server, port 9095) and has its own Admin
database (admin accounts + log of admin changes). The REST endpoints match the website's `AdminApi`
and models exactly, so only the addresses change (plus the interactive render mode fix below):

```json
"ApiBaseUrls": {
  "Users": "http://localhost:5200/",
  "Parking": "http://localhost:5200/",
  "Prices": "http://localhost:5200/"
}
```

Also, without these two lines every button and form on the site does nothing:
* `_Imports.razor`: add `@using Microsoft.AspNetCore.Components.Web`
* `Components/App.razor`: `<HeadOutlet @rendermode="InteractiveServer"/>` and `<Routes @rendermode="InteractiveServer"/>`

Notes:
* A price is the hourly rate of a facility. "Save price" with a facility name that does not exist
  returns 404 – create facilities with `POST /api/facilities` (`{name, address, latitude, longitude, pricePerHour}`).
  Deleting a price returns 409 (a facility always has a price).
* Spot status labels are mapped: Available = AVAILABLE, Booked = RESERVED, In Use = OCCUPIED,
  Unavailable = UNAVAILABLE.
* Deleting a spot that has reservations returns 409.
* Optional: an admin login page can call `POST /api/admin/login` with `{email, password}`.
  Admin accounts are in the Admin database (first account `admin@fsp.dk / admin123`). If the website
  sends the logged-in admin's email in the `X-Admin-Email` header, it is written to the audit log.

## Sefka – driver mobile app (`DriverApp`) and driver desktop app

* **Desktop app (JavaFX, this repository):** already connected. Login, registration (now with
  license plate), search, reserve, my reservations, cancel, pay and notifications all use the Java
  server. `DemoData` was replaced by `Session` (logged-in driver) and `ApiClient` (REST calls).
  Two fields were added to the screens: license plate (register) and card number (payments).
* **Android app:** still uses `DemoStore`. Use the REST API table above with base URL
  `http://10.0.2.2:9090` (emulator) or `http://localhost:9090` with `adb reverse tcp:9090 tcp:9090`
  (same trick as the staff app). `src/main/java/fsp/driverFrontend/ApiClient.java` shows every call.

## Szczepan – Parking application server (`driver-service/`)

Your business logic stays; only the data access changed:

* `repository/*Repository.java` are now plain interfaces (same methods as before, no `JpaRepository`).
  They are implemented by `repository/grpc/Grpc*Repository.java`, which call the Data Service
  over gRPC (`DataServiceClient`). `GrpcMapper` converts between gRPC messages and the models.
* `model/*` are plain Java objects (JPA annotations removed). New fields: `User.active`,
  `Vehicle.countryCode`, `ParkingSpot.accessible`, new class `IllegalParkingReport`.
* No database driver and no password in `application.properties`; the Data Service address is
  `dataservice.host` / `dataservice.port`. The server port is now **9090** (one server for driver
  and staff apps).
* Operations that change several tables are done in one transaction by the Data Service:
  * `ReservationService.create` → `reservationRepository.createAndLockSpot(...)` (fixes double booking)
  * `ReservationService.cancel` → `reservationRepository.cancel(...)` (reservation + spot + refund)
  * `PaymentService.pay` → `paymentRepository.save(...)` also confirms the reservation
  * `DriverService.register` → `userRepository.registerDriver(user, vehicle)`
* `DriverService.login` uses the new `AuthService` (roles `DRIVER` and `STAFF`, inactive accounts rejected).
* `@Transactional` was removed: transactions are now the job of the data tier.
* New package `admin/`: gRPC server (port 9095, `proto/parking_admin.proto`) used by the Admin backend.
  `AdminParkingService` checks the admin rules (unique facility names, prices >= 0, valid spot statuses)
  and stores the changes through the Data service, like the other use cases.
