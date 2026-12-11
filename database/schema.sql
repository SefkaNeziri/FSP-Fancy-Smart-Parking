-- Fancy Smart Parking - full database schema (PostgreSQL).
-- Use this file to create a local development database from scratch.
-- The shared Supabase database already has these tables; for it run only the files in
-- database/migrations/ that have not been applied yet.

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

CREATE TYPE spot_status AS ENUM ('AVAILABLE', 'RESERVED', 'OCCUPIED', 'OUT_OF_SERVICE');
CREATE TYPE reservation_status AS ENUM ('PENDING_PAYMENT', 'CONFIRMED', 'ACTIVE', 'COMPLETED', 'CANCELLED');
CREATE TYPE payment_status AS ENUM ('PENDING', 'COMPLETED', 'FAILED', 'REFUNDED');
CREATE TYPE notification_type AS ENUM ('RESERVATION_CONFIRMATION', 'EXPIRATION_WARNING', 'CANCELLATION');

CREATE TABLE users (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  email character varying NOT NULL UNIQUE,
  password_hash character varying NOT NULL,
  first_name character varying,
  last_name character varying,
  phone_number character varying,
  role character varying NOT NULL DEFAULT 'DRIVER',
  is_active boolean NOT NULL DEFAULT true,
  created_at timestamp with time zone NOT NULL DEFAULT now(),
  updated_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT users_pkey PRIMARY KEY (id)
);

CREATE TABLE vehicles (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  driver_id uuid NOT NULL,
  license_plate character varying NOT NULL,
  country_code character varying,
  brand character varying,
  model character varying,
  is_default boolean DEFAULT false,
  created_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT vehicles_pkey PRIMARY KEY (id),
  CONSTRAINT vehicles_driver_id_fkey FOREIGN KEY (driver_id) REFERENCES users(id)
);

CREATE TABLE parking_facilities (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  name character varying NOT NULL,
  address text NOT NULL,
  latitude double precision NOT NULL,
  longitude double precision NOT NULL,
  hourly_rate numeric NOT NULL CHECK (hourly_rate >= 0),
  created_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT parking_facilities_pkey PRIMARY KEY (id)
);

CREATE TABLE parking_spots (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  facility_id uuid NOT NULL,
  spot_number character varying NOT NULL,
  current_status spot_status NOT NULL DEFAULT 'AVAILABLE',
  is_accessible boolean NOT NULL DEFAULT false,
  CONSTRAINT parking_spots_pkey PRIMARY KEY (id),
  CONSTRAINT parking_spots_facility_id_fkey FOREIGN KEY (facility_id) REFERENCES parking_facilities(id)
);

CREATE TABLE reservations (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  driver_id uuid NOT NULL,
  spot_id uuid NOT NULL,
  vehicle_id uuid,
  start_time timestamp with time zone NOT NULL,
  end_time timestamp with time zone NOT NULL,
  total_price numeric NOT NULL CHECK (total_price >= 0),
  status reservation_status NOT NULL DEFAULT 'PENDING_PAYMENT',
  created_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT reservations_pkey PRIMARY KEY (id),
  CONSTRAINT reservations_driver_id_fkey FOREIGN KEY (driver_id) REFERENCES users(id),
  CONSTRAINT reservations_spot_id_fkey FOREIGN KEY (spot_id) REFERENCES parking_spots(id),
  CONSTRAINT reservations_vehicle_id_fkey FOREIGN KEY (vehicle_id) REFERENCES vehicles(id)
);

CREATE TABLE payments (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  reservation_id uuid NOT NULL,
  amount numeric NOT NULL CHECK (amount >= 0),
  payment_method character varying NOT NULL,
  payment_status payment_status NOT NULL DEFAULT 'PENDING',
  transaction_id character varying,
  paid_at timestamp with time zone,
  created_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT payments_pkey PRIMARY KEY (id),
  CONSTRAINT payments_reservation_id_fkey FOREIGN KEY (reservation_id) REFERENCES reservations(id)
);

CREATE TABLE notifications (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  driver_id uuid NOT NULL,
  reservation_id uuid,
  title character varying NOT NULL,
  message text NOT NULL,
  type notification_type NOT NULL,
  is_read boolean DEFAULT false,
  created_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT notifications_pkey PRIMARY KEY (id),
  CONSTRAINT notifications_driver_id_fkey FOREIGN KEY (driver_id) REFERENCES users(id),
  CONSTRAINT notifications_reservation_id_fkey FOREIGN KEY (reservation_id) REFERENCES reservations(id)
);

CREATE TABLE illegal_parking_reports (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  spot_id uuid NOT NULL,
  vehicle_id uuid,
  country_code character varying NOT NULL,
  license_plate character varying NOT NULL,
  note text,
  reported_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT illegal_parking_reports_pkey PRIMARY KEY (id),
  CONSTRAINT illegal_parking_reports_spot_id_fkey FOREIGN KEY (spot_id) REFERENCES parking_spots(id),
  CONSTRAINT illegal_parking_reports_vehicle_id_fkey FOREIGN KEY (vehicle_id) REFERENCES vehicles(id)
);
