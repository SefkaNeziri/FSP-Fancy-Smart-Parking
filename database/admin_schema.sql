-- Admin database (separate from the Parking Facility Database), used only by the Admin backend service.
-- The Admin backend creates these tables and a first admin account (admin@fsp.dk / admin123)
-- automatically on start, so running this file by hand is optional:
--   createdb fsp_admin
--   psql -d fsp_admin -f database/admin_schema.sql
-- On Supabase (one database only) the Admin backend simply uses its own schema "admin" in that database.

CREATE SCHEMA IF NOT EXISTS admin;
SET search_path TO admin;

CREATE TABLE IF NOT EXISTS admin_accounts (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    email         VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,   -- BCrypt
    full_name     VARCHAR(200) NOT NULL,
    is_active     BOOLEAN NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Every change an admin makes in the parking system (prices, spots, user status).
CREATE TABLE IF NOT EXISTS admin_audit_log (
    id          BIGSERIAL PRIMARY KEY,
    admin_email VARCHAR(255) NOT NULL,
    action      VARCHAR(100) NOT NULL,
    details     TEXT NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);
