-- Test data for a LOCAL development database (run after schema.sql).
-- Do not run this on the shared Supabase database.
--
-- Test accounts (email / password):
--   admin@fsp.dk  / admin123   (ADMIN  - admin website)
--   staff@fsp.dk  / staff123   (STAFF  - staff app, may also use the driver app)
--   driver@fsp.dk / driver123  (DRIVER - driver apps)

INSERT INTO users (id, email, password_hash, first_name, last_name, phone_number, role) VALUES
  ('11111111-1111-1111-1111-111111111111', 'admin@fsp.dk',  '$2a$10$TH0nAnaOxJ7pSzTXWsmoROsLe6Gq3wZ3LurFcjB4Dfs7U19ZBS3nS', 'Ada',   'Admin',  '+4511111111', 'ADMIN'),
  ('22222222-2222-2222-2222-222222222222', 'staff@fsp.dk',  '$2a$10$wOFRA.0VbF6CMAbqChEH7.tvqHxhFKSOKaT6h9.d8H6Apo1TOXXBi', 'Sam',   'Staff',  '+4522222222', 'STAFF'),
  ('33333333-3333-3333-3333-333333333333', 'driver@fsp.dk', '$2a$10$4ZlHCHcHyoA3w.8t3Kj9W.ohhtpr1AWrS9gkd/2y0zRyd/Y9/td3m', 'Dana',  'Driver', '+4533333333', 'DRIVER');

INSERT INTO vehicles (id, driver_id, license_plate, country_code, brand, model, is_default) VALUES
  ('44444444-4444-4444-4444-444444444444', '33333333-3333-3333-3333-333333333333', 'AB12345', 'DK', 'Toyota', 'Yaris', true);

INSERT INTO parking_facilities (id, name, address, latitude, longitude, hourly_rate) VALUES
  ('aaaaaaaa-0000-0000-0000-000000000001', 'City Center',   'Søndergade 1, 8700 Horsens',      55.8607, 9.8503, 20),
  ('aaaaaaaa-0000-0000-0000-000000000002', 'Shopping Mall', 'Bryggen 1, 8700 Horsens',         55.8662, 9.8364, 15),
  ('aaaaaaaa-0000-0000-0000-000000000003', 'University',    'Banegårdsgade 2, 8700 Horsens',   55.8628, 9.8426, 10);

INSERT INTO parking_spots (facility_id, spot_number, current_status, is_accessible) VALUES
  ('aaaaaaaa-0000-0000-0000-000000000001', 'A1', 'AVAILABLE', true),
  ('aaaaaaaa-0000-0000-0000-000000000001', 'A2', 'AVAILABLE', false),
  ('aaaaaaaa-0000-0000-0000-000000000001', 'A3', 'AVAILABLE', false),
  ('aaaaaaaa-0000-0000-0000-000000000002', 'B1', 'AVAILABLE', false),
  ('aaaaaaaa-0000-0000-0000-000000000002', 'B2', 'AVAILABLE', true),
  ('aaaaaaaa-0000-0000-0000-000000000003', 'C1', 'AVAILABLE', false),
  ('aaaaaaaa-0000-0000-0000-000000000003', 'C2', 'AVAILABLE', false);
