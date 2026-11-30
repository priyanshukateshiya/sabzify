/* ############################################################################
   Sabzify migration 004 - PaymentStatusHistory
   ----------------------------------------------------------------------------
   Run AFTER 003_SeedAccountPasswords.sql:

     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify ^
            -i Database\Migrations\004_PaymentStatusHistory.sql

   WHY THIS TABLE EXISTS
   ---------------------
   dbo.Payments records only a payment's CURRENT status. Admin/Payments.aspx can
   now settle a Cash-on-Delivery payment manually - Pending -> Completed - and
   that write left no trace of who did it or when: the ledger simply read
   "Completed" afterwards. For money, that is not good enough. This table is the
   trail: one row per status change, written in the SAME transaction as the
   change itself, so the two can never disagree.

   It deliberately mirrors dbo.OrderStatusHistory, which is this schema's
   existing audit table, down to the column that identifies the administrator:

     OrderStatusHistory   ChangedByAdminUserId INT NULL -> AdminUsers(AdminUserId)
     PaymentStatusHistory ChangedByAdminUserId INT NULL -> AdminUsers(AdminUserId)

   ChangedByAdminUserId is NULL for a change no administrator made - the row
   written when checkout creates the payment, for instance. It is never filled
   with a placeholder: an unknown actor is recorded as unknown.

   WHAT IS DELIBERATELY *NOT* HERE
   -------------------------------
     - No free-text note column. Nothing about a payment needs prose, and a note
       field is where personal or card-adjacent detail eventually gets written.
       The table holds the two statuses, the time, and the actor.
     - No refund workflow and no change to settlement eligibility. Only payments
       whose order is Delivered may be settled, exactly as before, and PaidOn is
       still never rewritten.

   THE BACKFILL
   ------------
   Payments that already exist get one row each so that no payment has an empty
   audit. That row is PreviousStatus = NULL, NewStatus = the status the payment
   holds right now: it records "this is the earliest state the audit knows", NOT
   a claim that the payment was created in that state. Changes made before this
   migration ran were never recorded and cannot be reconstructed.

   Repeatable: the table is created only if absent, and the backfill inserts
   only for payments that have no history row yet, so a re-run adds nothing.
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

PRINT N'--- 004_PaymentStatusHistory ---';
GO

/* The table depends on both dbo.Payments and dbo.AdminUsers. Fail loudly rather
   than create something half-wired if either is missing. */
IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL OR OBJECT_ID(N'dbo.AdminUsers', N'U') IS NULL
BEGIN
    RAISERROR(N'dbo.Payments and dbo.AdminUsers must exist first. Run SabzifyDatabase.sql before this migration.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.PaymentStatusHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentStatusHistory
    (
        PaymentStatusHistoryId  INT             IDENTITY (1, 1) NOT NULL,
        PaymentId               INT             NOT NULL,

        /* NULL only on the first row for a payment: there is no status before
           the one it was created with. */
        PreviousStatus          NVARCHAR(10)        NULL,
        NewStatus               NVARCHAR(10)    NOT NULL,

        ChangedDate             DATETIME2(0)    NOT NULL
            CONSTRAINT DF_PaymentStatusHistory_Changed DEFAULT (SYSUTCDATETIME()),

        /* NULL when no administrator was responsible - checkout creating the
           payment. Never a stand-in value. */
        ChangedByAdminUserId    INT                 NULL,

        CONSTRAINT PK_PaymentStatusHistory PRIMARY KEY CLUSTERED (PaymentStatusHistoryId)
    );

    PRINT N'Created dbo.PaymentStatusHistory.';
END
ELSE
BEGIN
    PRINT N'dbo.PaymentStatusHistory already exists.';
END
GO

/* Foreign keys, matching the conventions dbo.OrderStatusHistory already uses:
   CASCADE from the parent record, NO ACTION to the administrator so that an
   admin account cannot be removed while the trail still names them. */
IF OBJECT_ID(N'dbo.FK_PaymentStatusHistory_Payments', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentStatusHistory
        ADD CONSTRAINT FK_PaymentStatusHistory_Payments
            FOREIGN KEY (PaymentId) REFERENCES dbo.Payments (PaymentId) ON DELETE CASCADE;
    PRINT N'Added FK_PaymentStatusHistory_Payments.';
END
GO

IF OBJECT_ID(N'dbo.FK_PaymentStatusHistory_Admin', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentStatusHistory
        ADD CONSTRAINT FK_PaymentStatusHistory_Admin
            FOREIGN KEY (ChangedByAdminUserId) REFERENCES dbo.AdminUsers (AdminUserId);
    PRINT N'Added FK_PaymentStatusHistory_Admin.';
END
GO

/* The same three statuses CK_Payments_Status allows, so the trail can never
   record a status the payment itself could not hold. */
IF OBJECT_ID(N'dbo.CK_PaymentStatusHistory_NewStatus', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentStatusHistory
        ADD CONSTRAINT CK_PaymentStatusHistory_NewStatus
            CHECK (NewStatus IN (N'Pending', N'Completed', N'Refunded'));
    PRINT N'Added CK_PaymentStatusHistory_NewStatus.';
END
GO

IF OBJECT_ID(N'dbo.CK_PaymentStatusHistory_PreviousStatus', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentStatusHistory
        ADD CONSTRAINT CK_PaymentStatusHistory_PreviousStatus
            CHECK (PreviousStatus IS NULL
                   OR PreviousStatus IN (N'Pending', N'Completed', N'Refunded'));
    PRINT N'Added CK_PaymentStatusHistory_PreviousStatus.';
END
GO

/* A row that changes nothing is not a change. Catches a caller that writes an
   audit entry on an update which in fact moved no status. */
IF OBJECT_ID(N'dbo.CK_PaymentStatusHistory_Moves', N'C') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentStatusHistory
        ADD CONSTRAINT CK_PaymentStatusHistory_Moves
            CHECK (PreviousStatus IS NULL OR PreviousStatus <> NewStatus);
    PRINT N'Added CK_PaymentStatusHistory_Moves.';
END
GO

/* The child side of FK_PaymentStatusHistory_Payments, which SQL Server does not
   index for you. Every read of this table is "the history of one payment". */
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID(N'dbo.PaymentStatusHistory')
                 AND name = N'IX_PaymentStatusHistory_PaymentId')
BEGIN
    CREATE NONCLUSTERED INDEX IX_PaymentStatusHistory_PaymentId
        ON dbo.PaymentStatusHistory (PaymentId, ChangedDate);
    PRINT N'Created IX_PaymentStatusHistory_PaymentId.';
END
GO

/* Backfill: one opening row for every payment that has none. ChangedDate uses
   the payment's own PaidOn so the entry is not stamped with the migration time,
   and the administrator is left NULL because none is known. */
INSERT dbo.PaymentStatusHistory (PaymentId, PreviousStatus, NewStatus, ChangedDate, ChangedByAdminUserId)
SELECT  p.PaymentId, NULL, p.Status, p.PaidOn, NULL
FROM    dbo.Payments p
WHERE   NOT EXISTS (SELECT 1 FROM dbo.PaymentStatusHistory h WHERE h.PaymentId = p.PaymentId);

PRINT N'Backfilled ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' opening history row(s).';
GO

SELECT  CAST('rows'            COLLATE DATABASE_DEFAULT AS NVARCHAR(20)) AS Measure,
        CAST(CAST(COUNT(*) AS NVARCHAR(10)) COLLATE DATABASE_DEFAULT AS NVARCHAR(20)) AS Value
FROM    dbo.PaymentStatusHistory
UNION ALL
SELECT  CAST('payments w/o history' COLLATE DATABASE_DEFAULT AS NVARCHAR(20)),
        CAST(CAST(COUNT(*) AS NVARCHAR(10)) COLLATE DATABASE_DEFAULT AS NVARCHAR(20))
FROM    dbo.Payments p
WHERE   NOT EXISTS (SELECT 1 FROM dbo.PaymentStatusHistory h WHERE h.PaymentId = p.PaymentId);
GO

PRINT N'--- 004_PaymentStatusHistory complete ---';
GO

SET NOEXEC OFF;
GO
