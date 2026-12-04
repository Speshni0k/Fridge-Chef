# Database setup

The site uses PostgreSQL on [Supabase](https://supabase.com), project **Fridge-Chef** in Frankfurt (`eu-central-1`). Keep the database in the same region as the web host.

## Connecting

- Use the **Session pooler** connection (`aws-0-<region>.pooler.supabase.com`, port 5432). It works over IPv4, which most hosts need.
- The user name has the form `<role>.<project-ref>`.
- Add `SSL Mode=Require`. The app turns GSS encryption off itself, because Supabase doesn't use it.

## The app's own database role

The site connects as its own role, `fridge_app`, not as `postgres`. It owns every table in `public`. Supabase's API roles (`anon`, `authenticated`) get no access, and **Row Level Security is on for all tables** as an extra lock.

To create the role without sending its password anywhere, generate a SCRAM-SHA-256 verifier locally and pass only that:

```sql
CREATE ROLE fridge_app LOGIN PASSWORD 'SCRAM-SHA-256$4096:<salt>$<stored-key>:<server-key>';
GRANT USAGE, CREATE ON SCHEMA public TO fridge_app;
```

## Creating the tables

```
dotnet ef database update --project "Fridge Chef"
```

Run it with the connection string of the target database in `secrets.json`. The `EnableRowLevelSecurity` migration turns RLS on for every table that exists at that point. When you add a table later, add `ALTER TABLE "NewTable" ENABLE ROW LEVEL SECURITY;` to its migration.

## What's stored where

Everything is in the database: accounts, recipes and the **cookie encryption keys** (`DataProtectionKeys`), so restarts and redeploys don't log anyone out.
