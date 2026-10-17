/* ############################################################################
   Sabzify migration 001 - PasswordResetTokens: hashed OTP, resend cooldown,
                            account binding
   ----------------------------------------------------------------------------
   Run AFTER Database/SabzifyDatabase.sql, against the Sabzify database:

     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify ^
            -i Database\Migrations\001_PasswordResetTokens_Otp.sql

   -I (QUOTED_IDENTIFIER ON) is not optional. This script creates a filtered
   unique index, and any later statement whose plan touches one while
   QUOTED_IDENTIFIER is OFF dies with "Msg 8624 Internal Query Processor Error".
   The script sets it itself for its own batches; pass -I so the ad-hoc queries
   you run afterwards work too.

   WHAT THIS CHANGES AND WHY
   -------------------------
   SabzifyDatabase.sql created PasswordResetTokens to mirror the session-based
   reset flow that existed in AuthHelper.cs: a 6-digit code held as PLAINTEXT in
   a CHAR(6) column, a ForAdmin bit, a 10-minute expiry, no record of when the
   code was last sent and no link to the account it belongs to.

   The application now requires:
     - the OTP stored as a salted hash, never in plaintext          -> OtpHash, OtpSalt
     - a 30-second resend cooldown computed from server time        -> LastSentUtc, SendCount
     - the account identified and verified server-side              -> AccountType, AccountId
     - an explicit "this token is finished" flag and a used-at time -> IsActive, UsedUtc
     - at most one live OTP per account, enforced by the database    -> UX_..._OneActive

   COLUMN NAMING
   -------------
   The names below keep this project's existing conventions rather than
   introducing a second style. The mapping to the generic names is:
     CreatedAt  -> CreatedDate   (every other table in this schema uses ...Date)
     ExpiresAt  -> ExpiresUtc    (the column already shipped under this name)
     LastSentAt -> LastSentUtc   (matching ExpiresUtc)
     UsedAt     -> UsedUtc       (matching ExpiresUtc)

   SAFETY
   ------
   Repeatable: every step is guarded, so running this file twice changes nothing
   the second time. It adds and drops columns on PasswordResetTokens only, and
   touches no other table.

   One deliberate data loss, on this table only: rows that still hold a
   plaintext Code cannot be converted to a hash, because the hash is salted per
   token and the salt does not exist for them. Those rows are retired
   (IsActive = 0, IsUsed = 1) before the Code column is dropped. A password-reset
   token is disposable by nature - it expires in one minute - so the correct
   migration for a pending one is to invalidate it and let the visitor ask for
   another. No Users, AdminUsers, Orders, Products or other business row is read
   or written by this script.
   ############################################################################ */

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF DB_NAME() = N'master'
BEGIN
    RAISERROR(N'Refusing to run against master. Connect to the Sabzify database (-d Sabzify).', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.PasswordResetTokens', N'U') IS NULL
BEGIN
    RAISERROR(N'dbo.PasswordResetTokens does not exist. Run Database/SabzifyDatabase.sql first.', 16, 1);
    SET NOEXEC ON;
END
GO

PRINT N'--- 001_PasswordResetTokens_Otp ---';
GO

/* ---------------------------------------------------------------------------
   Step 1. Retire any token that predates this migration.

   Done first, while Code still exists, so nothing is left behind in a state
   the new application code would read as live.
   --------------------------------------------------------------------------- */
IF COL_LENGTH('dbo.PasswordResetTokens', 'Code') IS NOT NULL
BEGIN
    DECLARE @retired INT;

    UPDATE dbo.PasswordResetTokens
       SET IsUsed = 1
     WHERE IsUsed = 0;

    SET @retired = @@ROWCOUNT;
    PRINT N'Step 1: retired ' + CAST(@retired AS NVARCHAR(10)) + N' pre-migration token(s).';
END
ELSE
BEGIN
    PRINT N'Step 1: skipped (no plaintext Code column - already migrated).';
END
GO

/* ---------------------------------------------------------------------------
   Step 2. Add the new columns.

   Each is added NULLable (or with a default) so the ALTER succeeds on a table
   that already holds rows; the NOT NULL tightening happens in step 4 once the
   backfill in step 3 has run.
   --------------------------------------------------------------------------- */
IF COL_LENGTH('dbo.PasswordResetTokens', 'AccountType') IS NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ADD AccountType NVARCHAR(5) NULL;
    PRINT N'Step 2: added AccountType.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'AccountId') IS NULL
BEGIN
    -- Nullable on purpose. The flow must behave identically for an address that
    -- is not registered, so a token is only ever created for an account that was
    -- just looked up - but keeping this nullable means a future "silent token"
    -- for an unknown address would not need a schema change.
    ALTER TABLE dbo.PasswordResetTokens ADD AccountId INT NULL;
    PRINT N'Step 2: added AccountId.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'OtpHash') IS NULL
BEGIN
    -- Base64 of a SHA-256 digest is 44 characters; 128 leaves room for a longer
    -- digest later without another migration.
    ALTER TABLE dbo.PasswordResetTokens ADD OtpHash NVARCHAR(128) NULL;
    PRINT N'Step 2: added OtpHash.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'OtpSalt') IS NULL
BEGIN
    -- Base64 of 16 random bytes is 24 characters.
    ALTER TABLE dbo.PasswordResetTokens ADD OtpSalt NVARCHAR(32) NULL;
    PRINT N'Step 2: added OtpSalt.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'LastSentUtc') IS NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens
        ADD LastSentUtc DATETIME2(0) NULL;
    PRINT N'Step 2: added LastSentUtc.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'SendCount') IS NULL
BEGIN
    -- Counts OTPs delivered for this token (the first send plus every resend),
    -- so a single token cannot be used to mail an address indefinitely.
    ALTER TABLE dbo.PasswordResetTokens
        ADD SendCount INT NOT NULL
        CONSTRAINT DF_PasswordResetTokens_SendCount DEFAULT (1);
    PRINT N'Step 2: added SendCount.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'UsedUtc') IS NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ADD UsedUtc DATETIME2(0) NULL;
    PRINT N'Step 2: added UsedUtc.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'IsActive') IS NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens
        ADD IsActive BIT NOT NULL
        CONSTRAINT DF_PasswordResetTokens_IsActive DEFAULT (1);
    PRINT N'Step 2: added IsActive.';
END
GO

/* ---------------------------------------------------------------------------
   Step 3. Backfill.
   --------------------------------------------------------------------------- */

-- AccountType from the old ForAdmin bit.
IF COL_LENGTH('dbo.PasswordResetTokens', 'ForAdmin') IS NOT NULL
BEGIN
    EXEC sp_executesql N'
        UPDATE dbo.PasswordResetTokens
           SET AccountType = CASE WHEN ForAdmin = 1 THEN N''Admin'' ELSE N''User'' END
         WHERE AccountType IS NULL;';
    PRINT N'Step 3: AccountType backfilled from ForAdmin.';
END
GO

-- Any row still without an AccountType is a pre-migration row from a build that
-- had no ForAdmin either; treat it as a customer token. It is retired anyway.
UPDATE dbo.PasswordResetTokens
   SET AccountType = N'User'
 WHERE AccountType IS NULL;
GO

-- Retired rows get placeholders so the NOT NULL tightening below can proceed.
-- These hashes verify against nothing: OtpSalt is a marker, not base64, so
-- PasswordHasher.VerifyOtp rejects every candidate for them.
UPDATE dbo.PasswordResetTokens
   SET OtpHash  = ISNULL(OtpHash,  N'(migrated-no-hash)'),
       OtpSalt  = ISNULL(OtpSalt,  N'(migrated)'),
       IsActive = 0,
       IsUsed   = 1
 WHERE OtpHash IS NULL
    OR OtpSalt IS NULL;
GO

UPDATE dbo.PasswordResetTokens
   SET LastSentUtc = ISNULL(LastSentUtc, CreatedDate)
 WHERE LastSentUtc IS NULL;
GO

-- A row already flagged used but with no UsedUtc gets its creation time, which
-- is the only honest timestamp available for it.
UPDATE dbo.PasswordResetTokens
   SET UsedUtc = CreatedDate
 WHERE IsUsed = 1
   AND UsedUtc IS NULL;
GO

/* ---------------------------------------------------------------------------
   Step 4. Tighten to NOT NULL now that every row has a value.
   --------------------------------------------------------------------------- */
IF EXISTS (SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.PasswordResetTokens')
              AND name = N'AccountType' AND is_nullable = 1)
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ALTER COLUMN AccountType NVARCHAR(5) NOT NULL;
    PRINT N'Step 4: AccountType -> NOT NULL.';
END
GO

IF EXISTS (SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.PasswordResetTokens')
              AND name = N'OtpHash' AND is_nullable = 1)
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ALTER COLUMN OtpHash NVARCHAR(128) NOT NULL;
    PRINT N'Step 4: OtpHash -> NOT NULL.';
END
GO

IF EXISTS (SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.PasswordResetTokens')
              AND name = N'OtpSalt' AND is_nullable = 1)
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ALTER COLUMN OtpSalt NVARCHAR(32) NOT NULL;
    PRINT N'Step 4: OtpSalt -> NOT NULL.';
END
GO

IF EXISTS (SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.PasswordResetTokens')
              AND name = N'LastSentUtc' AND is_nullable = 1)
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ALTER COLUMN LastSentUtc DATETIME2(0) NOT NULL;
    PRINT N'Step 4: LastSentUtc -> NOT NULL.';
END
GO

/* ---------------------------------------------------------------------------
   Step 5. Constraints.
   --------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
                WHERE name = N'CK_PasswordResetTokens_AccountType')
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ADD CONSTRAINT CK_PasswordResetTokens_AccountType
        CHECK (AccountType IN (N'User', N'Admin'));
    PRINT N'Step 5: added CK_PasswordResetTokens_AccountType.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
                WHERE name = N'CK_PasswordResetTokens_SendCount')
BEGIN
    -- Five deliveries per token. Past that the visitor must start a new request,
    -- which is what stops one token mailing an address forever.
    ALTER TABLE dbo.PasswordResetTokens ADD CONSTRAINT CK_PasswordResetTokens_SendCount
        CHECK (SendCount BETWEEN 1 AND 5);
    PRINT N'Step 5: added CK_PasswordResetTokens_SendCount.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
                WHERE name = N'CK_PasswordResetTokens_UsedUtc')
BEGIN
    -- UsedUtc and IsUsed must agree, so "used" can never be recorded without
    -- when, nor a time without the flag.
    ALTER TABLE dbo.PasswordResetTokens ADD CONSTRAINT CK_PasswordResetTokens_UsedUtc
        CHECK ((IsUsed = 1 AND UsedUtc IS NOT NULL) OR (IsUsed = 0 AND UsedUtc IS NULL));
    PRINT N'Step 5: added CK_PasswordResetTokens_UsedUtc.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints
                WHERE name = N'CK_PasswordResetTokens_Expiry')
BEGIN
    ALTER TABLE dbo.PasswordResetTokens ADD CONSTRAINT CK_PasswordResetTokens_Expiry
        CHECK (ExpiresUtc > CreatedDate);
    PRINT N'Step 5: added CK_PasswordResetTokens_Expiry.';
END
GO

/* ---------------------------------------------------------------------------
   Step 6. Drop what the new design replaces.

   Code is removed because storing an OTP in plaintext is exactly what OtpHash
   exists to prevent. ForAdmin is removed because AccountType now carries the
   same fact and two columns meaning one thing drift apart. Both are dropped
   only after their dependent constraints and indexes, or the ALTER fails.
   --------------------------------------------------------------------------- */

-- The lookup index references ForAdmin, so it has to go before that column can
-- be dropped. Guarded on ForAdmin still existing, not merely on the index
-- existing: step 7 recreates the index under the same name over the new
-- columns, so an unguarded drop here would churn it on every re-run.
IF COL_LENGTH('dbo.PasswordResetTokens', 'ForAdmin') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.indexes
                WHERE name = N'IX_PasswordResetTokens_Lookup'
                  AND object_id = OBJECT_ID(N'dbo.PasswordResetTokens'))
BEGIN
    DROP INDEX IX_PasswordResetTokens_Lookup ON dbo.PasswordResetTokens;
    PRINT N'Step 6: dropped IX_PasswordResetTokens_Lookup (replaced below).';
END
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints
            WHERE name = N'CK_PasswordResetTokens_Code')
BEGIN
    ALTER TABLE dbo.PasswordResetTokens DROP CONSTRAINT CK_PasswordResetTokens_Code;
    PRINT N'Step 6: dropped CK_PasswordResetTokens_Code.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'Code') IS NOT NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens DROP COLUMN Code;
    PRINT N'Step 6: dropped plaintext Code column.';
END
GO

IF EXISTS (SELECT 1 FROM sys.default_constraints
            WHERE name = N'DF_PasswordResetTokens_Adm')
BEGIN
    ALTER TABLE dbo.PasswordResetTokens DROP CONSTRAINT DF_PasswordResetTokens_Adm;
    PRINT N'Step 6: dropped DF_PasswordResetTokens_Adm.';
END
GO

IF COL_LENGTH('dbo.PasswordResetTokens', 'ForAdmin') IS NOT NULL
BEGIN
    ALTER TABLE dbo.PasswordResetTokens DROP COLUMN ForAdmin;
    PRINT N'Step 6: dropped ForAdmin (superseded by AccountType).';
END
GO

/* ---------------------------------------------------------------------------
   Step 7. Indexes.
   --------------------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes
                WHERE name = N'IX_PasswordResetTokens_Lookup'
                  AND object_id = OBJECT_ID(N'dbo.PasswordResetTokens'))
BEGIN
    -- Covers "the live token for this address and account type", which is every
    -- read the verify, resend and reset steps make.
    CREATE INDEX IX_PasswordResetTokens_Lookup
        ON dbo.PasswordResetTokens (Email, AccountType, IsActive)
        INCLUDE (ExpiresUtc, LastSentUtc, Attempts, SendCount, IsUsed, AccountId);
    PRINT N'Step 7: created IX_PasswordResetTokens_Lookup.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
                WHERE name = N'UX_PasswordResetTokens_OneActive'
                  AND object_id = OBJECT_ID(N'dbo.PasswordResetTokens'))
BEGIN
    -- The invariant that makes "a resend invalidates the previous OTP" a
    -- guarantee rather than an intention: the database will not hold two live
    -- tokens for one account, whatever the application does. A resend has to
    -- retire the old row in the same transaction that inserts the new one, or
    -- the INSERT fails.
    CREATE UNIQUE INDEX UX_PasswordResetTokens_OneActive
        ON dbo.PasswordResetTokens (Email, AccountType)
        WHERE IsActive = 1;
    PRINT N'Step 7: created UX_PasswordResetTokens_OneActive.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
                WHERE name = N'IX_PasswordResetTokens_CreatedDate'
                  AND object_id = OBJECT_ID(N'dbo.PasswordResetTokens'))
BEGIN
    -- Supports the per-address request-rate check and the cleanup sweep.
    CREATE INDEX IX_PasswordResetTokens_CreatedDate
        ON dbo.PasswordResetTokens (CreatedDate DESC)
        INCLUDE (Email, AccountType);
    PRINT N'Step 7: created IX_PasswordResetTokens_CreatedDate.';
END
GO

/* ---------------------------------------------------------------------------
   Step 8. Report the final shape.
   --------------------------------------------------------------------------- */
PRINT N'';
PRINT N'dbo.PasswordResetTokens final columns:';

-- Catalog metadata collates as Latin1_General_CI_AS_KS_WS while this database is
-- SQL_Latin1_General_CP1_CI_AS, so concatenating a catalog name with a literal
-- raises Msg 451 without an explicit collation.
SELECT  column_id AS Ord,
        CAST(name COLLATE DATABASE_DEFAULT AS NVARCHAR(40)) AS Column_Name,
        CAST(TYPE_NAME(user_type_id) COLLATE DATABASE_DEFAULT AS NVARCHAR(20)) AS Type,
        CASE WHEN is_nullable = 1 THEN 'NULL' ELSE 'NOT NULL' END AS Nullability
FROM    sys.columns
WHERE   object_id = OBJECT_ID(N'dbo.PasswordResetTokens')
ORDER BY column_id;

SELECT COUNT(*) AS Token_Rows FROM dbo.PasswordResetTokens;
GO

PRINT N'--- 001_PasswordResetTokens_Otp complete ---';
GO

SET NOEXEC OFF;
GO
