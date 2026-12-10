# Gateway integration – what changed and what each app has to do

Branch: `feature/gateway-integration`. The architecture is unchanged: all apps → API Gateway → Java backends → database.

## Tested end to end (local PostgreSQL, all servers running)

* Driver desktop app → gateway → driver-service → database: login (wrong password, staff account allowed,
  admin rejected, deactivated account rejected), register, search, free spots, reserve, double booking
  rejected (10 requests at the same moment → 1 reservation), my reservations, failed and successful payment,
  receipt, cancel with refund, notifications.
* Staff app requests → gateway → staff backend → database: staff login (driver/admin rejected), expected plate
  on a spot, illegal parking reports (known and unknown car), invalid input → 400 with message.
* Admin website (unchanged code, only `appsettings.json`) → gateway → driver-service → database: users,
  deactivate/activate, prices, spots (add, change, delete, 409 when the spot has reservations).
* Cross-app: a reservation made in the driver app shows as "Booked" in the admin website, a staff report shows
  as "In Use", a price change in the admin website is used for new reservations.
* A stopped backend gives a readable 503 message in the apps; a stopped gateway gives
  "Cannot reach the API Gateway" in the desktop app.

## Second network technology: gRPC

SEP3 requires at least two network technologies. Besides REST, the driver desktop app now gets its
notifications over **gRPC** from the gateway (port 5267, contract `proto/notifications.proto`, Java and C#
code generated from the same file): one call for the list and a server stream that pushes new notifications
live while the notifications screen is open. Tested: a reservation and a cancellation appeared in the open
app after about 2 seconds; a stopped backend or gateway gives a readable message.
Only the gateway and the desktop app changed; the other apps are not affected.

## Everyone

* **Change the Supabase password** – the old one was committed in `driver-service/.../application.properties`
  and is still in the git history. Both Java backends now read it from the environment variable `DB_PASSWORD`.
* Run `database/migrations/001_admin_columns.sql` once in Supabase before starting the new driver-service.

## Christian – staff app (`FSP_StaffApp`)

Point the app at the gateway instead of the staff backend:

* `config/ApiConfig.java`: `BASE_URL = "http://localhost:5266"`
* `network/ApiClient.java`:
  * `"/api/staff-login"` → `"/api/staff/login"`
  * `"/api/parking-spots/" + Uri.encode(parkingSpot)` → `"/api/staff/parking-spots/" + Uri.encode(parkingSpot)`
  * `"/api/parking-spots/report"` → `"/api/staff/report"`
* `app/build.gradle.kts` (adbReverse task): `"tcp:9090", "tcp:9090"` → `"tcp:5266", "tcp:5266"`

The staff backend itself is unchanged, except a new `StaffErrorHandler` that answers invalid input
("Parking spot not found", "Invalid license plate format") with 400 and a message instead of 500.

## Wenshi – admin website (`Adminstration-web`)

Only `appsettings.json` changes; the code works as it is (tested):

```json
"ApiBaseUrls": {
  "Users": "http://localhost:5266/",
  "Parking": "http://localhost:5266/",
  "Prices": "http://localhost:5266/"
}
```

Notes: a price is the hourly rate of a facility, so "Save price" needs an existing facility name (otherwise 404)
and "Delete" on a price answers 409. Facilities can be created with `POST /api/admin/facilities`.
Spot statuses: Available, Booked, In Use, Unavailable. Optional admin login: `POST /api/admin/login`.

## Sefka – driver desktop app

Connected to the gateway with real data. `DemoData` was replaced by `Session` (logged-in driver) and
`ApiClient` (REST calls to `http://localhost:5266/api/driver`). Notifications use gRPC (`NotificationClient`,
port 5267) with live updates while the screen is open. New fields: license plate (register screen)
and card number (payments screen). The Android `DriverApp` still uses demo data.

## Szczepan – driver-service

* New `AdminController` / `AdminService` (`/api/admin/...`) for the admin website: users, facilities/prices, spots.
* `ParkingSpotRepository.reserveIfAvailable` – the spot is locked with one SQL `UPDATE ... WHERE current_status = 'AVAILABLE'`,
  so two drivers cannot reserve the same spot (NFR5).
* Login: role check (DRIVER and STAFF may use the driver app) and deactivated accounts are rejected.
* New fields: `User.active`, `ParkingSpot.accessible`, `Vehicle.countryCode` (columns from the migration).
* `ApiErrorHandler` sends errors as JSON with a readable `message`.
* `application.properties`: password from `DB_PASSWORD` instead of the plain password.

## Maciej – API Gateway

* All routes forward to the backends through `BackendClient` (addresses in `appsettings.json` → `Backends`).
* Removed the gateway's own in-memory copies (notification list, reminder timer, gRPC demo service, admin test
  lists): notifications, reminders and admin data now come from the database through the driver-service.
* No HTTPS redirect, so the apps can use `http://localhost:5266`.
* gRPC notification service (`Grpc/NotificationGrpcService.cs`) on port 5267; ports are in `appsettings.json` → `Kestrel`.
