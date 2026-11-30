# Sabzify database

The application reads **everything** from SQL Server. There is no in-memory
fallback any more: with no database reachable the site renders empty states and
nobody can sign in.

## Setting it up

Run these **in order**, against a database called `Sabzify`.

```bat
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "IF DB_ID('Sabzify') IS NULL CREATE DATABASE Sabzify;"

sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify -i Database\SabzifyDatabase.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify -i Database\Migrations\001_PasswordResetTokens_Otp.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify -i Database\Migrations\002_StoreSettings.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify -i Database\Migrations\003_SeedAccountPasswords.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify -i Database\Migrations\004_PaymentStatusHistory.sql
```

**004 is not optional.** Checkout writes an opening row into
`PaymentStatusHistory` inside the same transaction that creates the payment, so
on a database without that table placing an order fails.

`sqlcmd` is at
`C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE`.

**Pass `-I`.** `sqlcmd` defaults `QUOTED_IDENTIFIER` to OFF, and this schema has
filtered indexes; any later statement whose plan touches one then fails with
*Msg 8624, Internal Query Processor Error*. The scripts set it ON for their own
batches, so they run either way — it is the ad-hoc queries you type afterwards
that break. (The .NET SqlClient sets it ON by default, so the application is
unaffected.)

Every one of these scripts is **repeatable**. Running the set again changes
nothing: tables are created only when absent, seed rows only when the table is
empty, and migration 003 only touches an account whose password is still unset.

## What each file does

| File | Purpose |
|---|---|
| `SabzifyDatabase.sql` | Creates the 14 base tables and seeds them: 4 categories, 1 payment method, 48 products (ids 1-48 preserved), 3 customers, 3 administrators, 4 orders with 26 items. |
| `Migrations/001_PasswordResetTokens_Otp.sql` | Reshapes `PasswordResetTokens` for the OTP flow: hashed OTP + salt, resend cooldown timestamps, account binding, `IsActive`/`UsedUtc`, and a unique filtered index allowing at most one live token per account. Drops the plaintext `Code` column. |
| `Migrations/002_StoreSettings.sql` | Adds `StoreSettings` and seeds `DeliveryCharge` (20), `OrderDiscount` (10) and `FreeDeliveryThreshold` (0) — figures that used to be JavaScript constants on Cart and Checkout that disagreed with each other. |
| `Migrations/003_SeedAccountPasswords.sql` | Gives the six seeded demo accounts a working PBKDF2 password. Without it they exist but nobody can sign in, because the seed writes an unusable `!SET-ME!` hash. |
| `Migrations/004_PaymentStatusHistory.sql` | Adds `PaymentStatusHistory`, the audit trail for payment status changes: one row per change, written in the same transaction as the change. Records who settled a Cash-on-Delivery payment and when. Required — checkout writes to it. |
| `Proposed/01_FK_Index_Coverage.sql` | Pre-existing analysis script. Not part of the setup. |

## Demo accounts

`003_SeedAccountPasswords.sql` restores the six accounts the old in-memory
`AuthHelper` had, with the same passwords. Those passwords are in the Git
history of `AuthHelper`, so **treat all six as public**. Change them through
the application, or delete the accounts, before this site is exposed to anyone.

| Type | Email | Password |
|---|---|---|
| Customer | pratik@gmail.com | `Pratik@123` |
| Customer | vivek@gmail.com | `Vivek@123` |
| Customer | pratik.nakum@example.com | `Password123` |
| Admin | priyanshu@gmail.com | `Priyanshu@123` |
| Admin | admin@sabzify.com | `Admin@123` |
| Admin | admin@gmail.com | `Admin@123` |

Passwords are stored as PBKDF2-HMAC-SHA256, 100 000 iterations, with a 128-bit
random salt per account (`PasswordHasher`). `PasswordHash` holds
`PBKDF2-SHA256$<iterations>$<base64 key>` and `PasswordSalt` the base64 salt, so
the cost can be raised later without invalidating existing rows.

## Pointing the application at a different server

Change only the `Data Source` in `sabzify/Web.config`:

```xml
<add name="SabzifyDb"
     connectionString="Data Source=.\SQLEXPRESS;Initial Catalog=Sabzify;Integrated Security=True;MultipleActiveResultSets=True;Connect Timeout=30"
     providerName="System.Data.SqlClient" />
```

No connection string exists anywhere in C# — the `Db` class (in `sabzify/Home.aspx.cs`) reads this one entry and
every repository goes through it.

## Email (password-reset link)

Nothing is sent until SMTP is configured, and the reset pages say so rather than
pretending a link went out. Put the two secrets — and **only** the two secrets —
in `sabzify/App_Data/smtp.local.config`, which `Web.config` already pulls in and
`.gitignore` already excludes:

```xml
<appSettings>
  <add key="SmtpUsername" value="you@gmail.com" />
  <add key="SmtpPassword" value="your16charapppassword" />
</appSettings>
```

Do **not** add `SmtpHost` or `SmtpFromEmail` here. They already live in
`Web.config`, and because the keys in this file win over the ones there, a
copy-pasted placeholder would silently override the real sender address.

Never put `SmtpUsername` or `SmtpPassword` in `Web.config` itself — that file is
tracked by Git. (It has happened: a pasted App Password was found there on
2026-10-18 and had to be moved.)

For Gmail that must be an **App Password** from a 2FA-enabled account; a normal
account password is refused. Store it as the bare 16 characters: Google displays
it as four space-separated groups, and the spaces will fail authentication —
with a misleading `net_io_connectionclosed` transport error rather than a clear
rejection. See the `Classify()` comment in `EmailService`.
