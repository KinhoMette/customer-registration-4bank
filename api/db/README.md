# Local database setup

## Purpose

`setup-local.sql` prepares a local PostgreSQL 14 server for the API:

- database `customer_registration`
- role `customer_registration_owner`: owns the database and the `public` schema, runs EF Core migrations, and can create databases (needed by integration tests)
- role `customer_registration_app`: runtime role used by the API. Table grants (`SELECT`, `INSERT`, no `UPDATE`/`DELETE` on `consent_records`) are applied after the first migration, not by this script.

The script contains no password. It revokes the default `PUBLIC` privileges on the database and on the `public` schema, and allows `CONNECT` only to the two roles. It is safe to re-run: existing roles and the database are kept, and passwords are not changed on a re-run.

## Prerequisites

- PostgreSQL 14 and the `psql` client.
- A PostgreSQL superuser to run the script once.
- The owner currently has no PostgreSQL superuser password. Two options:
  1. Run the script later with an existing superuser.
  2. Create a user-owned PostgreSQL 14 instance on another port (for example 5433) with `initdb`, and run the script against it. Use `-p 5433` in the commands below.

Nothing here has been run yet.

## Run the script

Prompt for the passwords so they never appear in the repository or in shell history (PowerShell):

```powershell
$ownerPw = Read-Host "Owner role password" -AsSecureString
$appPw   = Read-Host "App role password"   -AsSecureString
$o = [System.Net.NetworkCredential]::new('', $ownerPw).Password
$a = [System.Net.NetworkCredential]::new('', $appPw).Password

psql -U postgres -h localhost -p 5432 -d postgres `
  -v owner_password="$o" -v app_password="$a" `
  -f api/db/setup-local.sql
```

Replace `postgres` and `5432` with your superuser and port. Avoid passwords containing characters that make URL connection strings awkward (`@`, `:`, `/`), or percent-encode them below.

Verify:

```powershell
psql -U postgres -h localhost -p 5432 -d postgres -c "\l customer_registration" -c "\du customer_registration_*"
```

## User-secrets

Run from the repository root. Replace the placeholders with your own values.

```powershell
$p = "api/src/CustomerRegistration.Api"
dotnet user-secrets set "ConnectionStrings:CustomerRegistration" "Host=localhost;Port=5432;Database=customer_registration;Username=customer_registration_app;Password=<APP_PASSWORD>" --project $p
dotnet user-secrets set "ConnectionStrings:CustomerRegistrationMigrations" "Host=localhost;Port=5432;Database=customer_registration;Username=customer_registration_owner;Password=<OWNER_PASSWORD>" --project $p
```

Connection string names follow `design.md` (`CustomerRegistration` for the app role, `CustomerRegistrationMigrations` for the owner role). If the code uses a different name, such as `ConnectionStrings:Default`, set that one instead.

Generate the two base64 32-byte keys (PowerShell RNG) and store them:

```powershell
function New-Key { $b = [byte[]]::new(32); [System.Security.Cryptography.RandomNumberGenerator]::Fill($b); [Convert]::ToBase64String($b) }
dotnet user-secrets set "Crypto:EncryptionKey" (New-Key) --project $p
dotnet user-secrets set "Crypto:HmacKey" (New-Key) --project $p
```

Keep a private backup of the keys: losing the encryption key makes stored SSNs unreadable. Never commit them.

## Integration tests

`CUSTOMER_REGISTRATION_TEST_DB` is the owner-role connection string to the server, not to a database. The tests create and drop their own temporary databases, which is why the owner role has `CREATEDB`.

```powershell
$env:CUSTOMER_REGISTRATION_TEST_DB = "Host=localhost;Port=5432;Username=customer_registration_owner;Password=<OWNER_PASSWORD>"
```

Set it in the terminal that runs `dotnet test`, or as a user environment variable. Do not commit it.

## Security check (S22)

Before use, confirm the server listens only on the local machine:

```powershell
psql -U postgres -h localhost -p 5432 -d postgres -c "SHOW listen_addresses;"
```

Expected: `localhost`. If not, set `listen_addresses = 'localhost'` in `postgresql.conf` and restart the service.

## Apply the grants

Run this once after the first migration has created the tables (`dotnet ef database update` with the owner connection string). It is safe to re-run. Run it as the owner role, which owns the tables:

```powershell
psql -U customer_registration_owner -h localhost -p 5432 -d customer_registration -f api/db/grants.sql
```

`grants.sql` gives `customer_registration_app` `USAGE` on schema `public` and `SELECT, INSERT` on `customers` and `consent_records`. Nothing else is granted, so consent records are append-only. Re-run it after a later migration that adds tables the API must access.

Nothing here has been run yet.

## Verify

Connect as the app role (psql prompts for its password):

```powershell
psql -U customer_registration_app -h localhost -p 5432 -d customer_registration
```

Then run:

```sql
SELECT count(*) FROM consent_records;   -- succeeds
UPDATE consent_records SET ip_address = ip_address;   -- must fail: permission denied for table consent_records
DELETE FROM consent_records;            -- must fail: permission denied for table consent_records
TRUNCATE consent_records;               -- must fail: permission denied for table consent_records
UPDATE customers SET id = id;           -- must fail: permission denied for table customers
```

Each of the four statements marked "must fail" must return `ERROR:  permission denied for table ...`. To list the granted privileges, run `\dp customers consent_records` as any role: the app role must show only `r` (SELECT) and `a` (INSERT).
