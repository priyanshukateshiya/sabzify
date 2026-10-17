/* ############################################################################
   Sabzify migration 002 - StoreSettings
   ----------------------------------------------------------------------------
   Run AFTER 001_PasswordResetTokens_Otp.sql:

     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify ^
            -i Database\Migrations\002_StoreSettings.sql

   WHY THIS TABLE EXISTS
   ---------------------
   The delivery charge and the order discount are business data, and before this
   they were written into three places that did not agree with each other:

     Cart.aspx     var DELIVERY = 20, DISCOUNT = 10;   (JavaScript)
     Checkout.aspx the same pair, restated in its own script
     the seeded orders    40/20, 30/10, 50/30 and 0/0

   so the figure a customer saw in the cart was not necessarily the figure their
   order was written with. One row per setting, read once at checkout, removes
   that whole class of disagreement and lets the amounts change without a
   rebuild.

   WHAT IS DELIBERATELY *NOT* HERE
   -------------------------------
   No new pricing rules are invented. The seeded values reproduce exactly what
   the pages already did - a flat charge and a flat discount on a non-empty
   cart. FreeDeliveryThreshold is included because Bill.aspx already renders
   "FREE" when DeliveryCharge is 0 and had no way to ever produce that; it is
   seeded at 0, which means "never", so behaviour is unchanged until someone
   sets it.

   Repeatable: the table is created only if absent and each row inserted only if
   its key is missing, so a re-run cannot overwrite a value an operator has
   changed.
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

PRINT N'--- 002_StoreSettings ---';
GO

IF OBJECT_ID(N'dbo.StoreSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StoreSettings
    (
        SettingKey      NVARCHAR(50)    NOT NULL,
        SettingValue    NVARCHAR(100)   NOT NULL,
        [Description]   NVARCHAR(200)       NULL,
        ModifiedDate    DATETIME2(0)    NOT NULL
            CONSTRAINT DF_StoreSettings_Modified DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_StoreSettings PRIMARY KEY CLUSTERED (SettingKey)
    );

    PRINT N'Created dbo.StoreSettings.';
END
ELSE
BEGIN
    PRINT N'dbo.StoreSettings already exists.';
END
GO

/* Each row is inserted only when its key is absent, so an operator's edited
   value survives a re-run of this script. */
MERGE dbo.StoreSettings AS target
USING (VALUES
    (N'DeliveryCharge',        N'20',
     N'Flat delivery charge added to every order, in rupees.'),
    (N'OrderDiscount',         N'10',
     N'Flat discount subtracted from every non-empty order, in rupees.'),
    (N'FreeDeliveryThreshold', N'0',
     N'Subtotal at or above which delivery is free. 0 disables free delivery.')
) AS source (SettingKey, SettingValue, [Description])
ON target.SettingKey = source.SettingKey
WHEN NOT MATCHED BY TARGET THEN
    INSERT (SettingKey, SettingValue, [Description])
    VALUES (source.SettingKey, source.SettingValue, source.[Description]);

PRINT N'Seeded ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + N' missing setting(s).';
GO

SELECT  CAST(SettingKey   COLLATE DATABASE_DEFAULT AS NVARCHAR(30)) AS Setting,
        CAST(SettingValue COLLATE DATABASE_DEFAULT AS NVARCHAR(20)) AS Value
FROM    dbo.StoreSettings
ORDER BY SettingKey;
GO

PRINT N'--- 002_StoreSettings complete ---';
GO

SET NOEXEC OFF;
GO
