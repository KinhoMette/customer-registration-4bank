-- Local development setup for customer-registration-4bank (PostgreSQL 14).
--
-- Creates:
--   * database  customer_registration
--   * role      customer_registration_owner  (owns the database and schema, runs migrations)
--   * role      customer_registration_app    (runtime role used by the API)
--
-- No password is stored in this file. Pass both with psql variables:
--   psql -U <superuser> -h localhost -p <port> -d postgres ^
--        -v owner_password=<value> -v app_password=<value> -f api/db/setup-local.sql
-- See api/db/README.md.
--
-- Safe to re-run: existing roles and database are left as they are (passwords are NOT
-- changed on a re-run). Table-level grants for the app role are applied after the first
-- migration, not here.
--
-- Note: psql does not expand variables inside $$ blocks, so existence checks use
-- SELECT format(...) ... \gexec instead of DO blocks.

\set ON_ERROR_STOP on

-- Fail early with a clear error if a variable was not provided.
\if :{?owner_password}
\else
  \echo 'Missing variable: pass -v owner_password=...'
  \quit
\endif
\if :{?app_password}
\else
  \echo 'Missing variable: pass -v app_password=...'
  \quit
\endif

-- 1. Roles (created only if missing).
SELECT format('CREATE ROLE customer_registration_owner LOGIN CREATEDB PASSWORD %L', :'owner_password')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'customer_registration_owner')
\gexec

SELECT format('CREATE ROLE customer_registration_app LOGIN PASSWORD %L', :'app_password')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'customer_registration_app')
\gexec

-- The owner role needs CREATEDB so integration tests can create and drop temporary databases.
-- The app role gets no elevated attributes.
ALTER ROLE customer_registration_owner NOSUPERUSER NOCREATEROLE;
ALTER ROLE customer_registration_app NOSUPERUSER NOCREATEDB NOCREATEROLE;

-- 2. Database (created only if missing).
SELECT 'CREATE DATABASE customer_registration OWNER customer_registration_owner ENCODING ''UTF8'''
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'customer_registration')
\gexec

-- 3. Restrict CONNECT to the two roles.
REVOKE ALL ON DATABASE customer_registration FROM PUBLIC;
GRANT CONNECT ON DATABASE customer_registration TO customer_registration_owner, customer_registration_app;

-- 4. Schema privileges inside the new database.
\connect customer_registration

ALTER SCHEMA public OWNER TO customer_registration_owner;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO customer_registration_app;

\echo 'Setup finished. Next: grant table privileges to customer_registration_app after the first migration.'
