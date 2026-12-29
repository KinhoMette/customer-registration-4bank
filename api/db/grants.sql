-- grants.sql: runtime privileges for the API role (PostgreSQL 14).
--
-- When to run:
--   After setup-local.sql and after the first EF Core migration (InitialCreate)
--   has created the tables `customers` and `consent_records`. Re-run it after
--   any later migration that adds tables the API must access.
--
-- Who runs it:
--   The owner role `customer_registration_owner` (the owner of the tables),
--   connected to the database `customer_registration`.
--
-- How to run (from the repository root; psql prompts for the owner password):
--   psql -U customer_registration_owner -h localhost -p 5432 -d customer_registration -f api/db/grants.sql
--
-- Safe to re-run: REVOKE and GRANT are idempotent. The script contains no password.
--
-- Design (design.md, S10, R9.5): consent_records is append-only for the app role.
-- The API has no update, delete or list endpoints, so the app role gets only what
-- the create and get-by-id endpoints need.

\set ON_ERROR_STOP on

-- Start from a known state: remove any table privileges the app role has
-- received earlier, so re-running also corrects drift.
REVOKE ALL PRIVILEGES ON TABLE public.customers FROM customer_registration_app;
REVOKE ALL PRIVILEGES ON TABLE public.consent_records FROM customer_registration_app;

-- Resolve objects in the public schema.
GRANT USAGE ON SCHEMA public TO customer_registration_app;

-- customers: insert on registration, select on get-by-id and the duplicate check.
-- No UPDATE: no endpoint changes a customer. No DELETE or TRUNCATE.
GRANT SELECT, INSERT ON TABLE public.customers TO customer_registration_app;

-- consent_records: append-only. No UPDATE, DELETE, TRUNCATE, REFERENCES or TRIGGER.
GRANT SELECT, INSERT ON TABLE public.consent_records TO customer_registration_app;

-- No sequence grants: both tables use GUID primary keys (no serial or identity columns).
-- No ALTER DEFAULT PRIVILEGES: it would silently give the app role access to future
-- tables. New tables must receive an explicit, reviewed grant here instead.
