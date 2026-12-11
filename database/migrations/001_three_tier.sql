-- Migration 001: columns needed by the 3-tier version (admin features).
-- Safe to run on the shared Supabase database: it only ADDS things and can be run twice.
-- Run it once in the Supabase SQL editor before starting the Data Service.

-- Admin can deactivate accounts (use case 10). Inactive users cannot log in.
ALTER TABLE users ADD COLUMN IF NOT EXISTS is_active boolean NOT NULL DEFAULT true;

-- Admin marks spots as accessible (use case 12).
ALTER TABLE parking_spots ADD COLUMN IF NOT EXISTS is_accessible boolean NOT NULL DEFAULT false;

-- Staff app reads the country code of a car (already added by the staff backend in most setups).
ALTER TABLE vehicles ADD COLUMN IF NOT EXISTS country_code character varying;

-- "Unavailable" in the admin website is stored as the existing spot status OUT_OF_SERVICE,
-- so the spot_status type does not need to change.

-- Reports from the staff app (already exists if the staff backend created it).
CREATE TABLE IF NOT EXISTS illegal_parking_reports (
  id uuid NOT NULL DEFAULT uuid_generate_v4(),
  spot_id uuid NOT NULL REFERENCES parking_spots(id),
  vehicle_id uuid REFERENCES vehicles(id),
  country_code character varying NOT NULL,
  license_plate character varying NOT NULL,
  note text,
  reported_at timestamp with time zone NOT NULL DEFAULT now(),
  CONSTRAINT illegal_parking_reports_pkey PRIMARY KEY (id)
);
