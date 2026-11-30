/* ============================================================================
   Sabzify - schema-only script, generated FROM THE LIVE DATABASE
   ----------------------------------------------------------------------------
   This file was not hand-written and was not derived from SabzifyDatabase.sql.
   It was extracted from the running Sabzify database, which is the source of
   truth, using Microsoft's DacFx tooling:

       sqlpackage /Action:Extract   ->  Sabzify.dacpac   (schema only)
       sqlpackage /Action:Script    ->  the DDL below

   PROVENANCE
     Generated on       2026-10-17
     Source server      (localdb)\MSSQLLocalDB   [instance prem\LOCALDB#00E2336F]
     Source database    Sabzify  (ONLINE, compatibility level 170)
     Database collation SQL_Latin1_General_CP1_CI_AS
     SQL Server         17.0.4025.3
     Tool               SqlPackage 170.4.53.0 (Microsoft.SqlServer.Dac)

   WHAT IS IN HERE
     15 tables                144 columns              14 identity columns
     15 primary keys          10 unique constraints    17 foreign keys
     28 check constraints     43 default constraints   15 indexes (4 filtered)

     Each count was verified against the live catalog views after generation.
     The database contains no views, stored procedures, functions, triggers,
     user-defined types or non-dbo schemas, so none appear below.

   WHAT IS NOT IN HERE
     - No table data and no seed INSERT statements. This is schema only.
     - No CREATE DATABASE and no USE statement. Like SabzifyDatabase.sql, this
       script creates objects inside whichever database is current, so select
       the target database before running it.
     - No users, roles, logins or permissions.

   HOW TO RUN
     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d <TargetDatabase> ^
            -i Database\Sabzify.sql

     Pass -I. This schema has filtered indexes, and sqlcmd defaults
     QUOTED_IDENTIFIER to OFF, which makes any later statement whose plan
     touches one fail with Msg 8624.

   NOTE
     Unlike SabzifyDatabase.sql, this script is NOT re-runnable. It contains
     bare CREATE statements with no IF OBJECT_ID(...) IS NULL guards, because
     it is a faithful dump of the live schema rather than an idempotent
     installer. Run it against an empty database.
   ============================================================================ */

PRINT N'Creating Table [dbo].[Addresses]...';


GO
CREATE TABLE [dbo].[Addresses] (
    [AddressId]    INT            IDENTITY (1, 1) NOT NULL,
    [UserId]       INT            NOT NULL,
    [FullName]     NVARCHAR (100) NOT NULL,
    [CountryCode]  NVARCHAR (4)   NOT NULL,
    [Phone]        NVARCHAR (16)  NOT NULL,
    [Building]     NVARCHAR (150) NOT NULL,
    [Area]         NVARCHAR (150) NOT NULL,
    [Landmark]     NVARCHAR (100) NULL,
    [City]         NVARCHAR (50)  NOT NULL,
    [State]        NVARCHAR (50)  NOT NULL,
    [Pincode]      CHAR (6)       NOT NULL,
    [AddressType]  NVARCHAR (10)  NOT NULL,
    [IsDefault]    BIT            NOT NULL,
    [IsActive]     BIT            NOT NULL,
    [CreatedDate]  DATETIME2 (0)  NOT NULL,
    [ModifiedDate] DATETIME2 (0)  NULL,
    CONSTRAINT [PK_Addresses] PRIMARY KEY CLUSTERED ([AddressId] ASC)
);


GO
PRINT N'Creating Index [dbo].[Addresses].[UX_Addresses_OneDefaultPerUser]...';


GO
CREATE UNIQUE NONCLUSTERED INDEX [UX_Addresses_OneDefaultPerUser]
    ON [dbo].[Addresses]([UserId] ASC) WHERE ([IsDefault]=(1) AND [IsActive]=(1));


GO
PRINT N'Creating Index [dbo].[Addresses].[IX_Addresses_UserId]...';


GO
CREATE NONCLUSTERED INDEX [IX_Addresses_UserId]
    ON [dbo].[Addresses]([UserId] ASC) WHERE ([IsActive]=(1));


GO
PRINT N'Creating Table [dbo].[AdminUsers]...';


GO
CREATE TABLE [dbo].[AdminUsers] (
    [AdminUserId]        INT            IDENTITY (1, 1) NOT NULL,
    [Email]              NVARCHAR (256) NOT NULL,
    [PasswordHash]       NVARCHAR (256) NOT NULL,
    [PasswordSalt]       NVARCHAR (64)  NULL,
    [FullName]           NVARCHAR (100) NULL,
    [Mobile]             NVARCHAR (16)  NULL,
    [ProfilePhotoPath]   NVARCHAR (120) NULL,
    [Language]           CHAR (2)       NOT NULL,
    [EmailNotifications] BIT            NOT NULL,
    [SmsAlerts]          BIT            NOT NULL,
    [IsActive]           BIT            NOT NULL,
    [CreatedDate]        DATETIME2 (0)  NOT NULL,
    [ModifiedDate]       DATETIME2 (0)  NULL,
    CONSTRAINT [PK_AdminUsers] PRIMARY KEY CLUSTERED ([AdminUserId] ASC),
    CONSTRAINT [UQ_AdminUsers_Email] UNIQUE NONCLUSTERED ([Email] ASC)
);


GO
PRINT N'Creating Table [dbo].[CartItems]...';


GO
CREATE TABLE [dbo].[CartItems] (
    [CartItemId] INT           IDENTITY (1, 1) NOT NULL,
    [CartId]     INT           NOT NULL,
    [ProductId]  INT           NOT NULL,
    [Quantity]   INT           NOT NULL,
    [AddedDate]  DATETIME2 (0) NOT NULL,
    CONSTRAINT [PK_CartItems] PRIMARY KEY CLUSTERED ([CartItemId] ASC),
    CONSTRAINT [UQ_CartItems_CartProduct] UNIQUE NONCLUSTERED ([CartId] ASC, [ProductId] ASC)
);


GO
PRINT N'Creating Table [dbo].[Carts]...';


GO
CREATE TABLE [dbo].[Carts] (
    [CartId]       INT           IDENTITY (1, 1) NOT NULL,
    [UserId]       INT           NOT NULL,
    [CreatedDate]  DATETIME2 (0) NOT NULL,
    [ModifiedDate] DATETIME2 (0) NULL,
    CONSTRAINT [PK_Carts] PRIMARY KEY CLUSTERED ([CartId] ASC),
    CONSTRAINT [UQ_Carts_UserId] UNIQUE NONCLUSTERED ([UserId] ASC)
);


GO
PRINT N'Creating Table [dbo].[Categories]...';


GO
CREATE TABLE [dbo].[Categories] (
    [CategoryId]   INT            IDENTITY (1, 1) NOT NULL,
    [Name]         NVARCHAR (50)  NOT NULL,
    [Description]  NVARCHAR (200) NOT NULL,
    [Status]       NVARCHAR (8)   NOT NULL,
    [CreatedDate]  DATETIME2 (0)  NOT NULL,
    [ModifiedDate] DATETIME2 (0)  NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY CLUSTERED ([CategoryId] ASC),
    CONSTRAINT [UQ_Categories_Name] UNIQUE NONCLUSTERED ([Name] ASC)
);


GO
PRINT N'Creating Table [dbo].[OrderItems]...';


GO
CREATE TABLE [dbo].[OrderItems] (
    [OrderItemId] INT             IDENTITY (1, 1) NOT NULL,
    [OrderId]     INT             NOT NULL,
    [LineNumber]  INT             NOT NULL,
    [ProductId]   INT             NULL,
    [ProductName] NVARCHAR (100)  NOT NULL,
    [Unit]        NVARCHAR (10)   NOT NULL,
    [Quantity]    INT             NOT NULL,
    [Price]       DECIMAL (10, 2) NOT NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY CLUSTERED ([OrderItemId] ASC),
    CONSTRAINT [UQ_OrderItems_Line] UNIQUE NONCLUSTERED ([OrderId] ASC, [LineNumber] ASC)
);


GO
PRINT N'Creating Index [dbo].[OrderItems].[IX_OrderItems_OrderId]...';


GO
CREATE NONCLUSTERED INDEX [IX_OrderItems_OrderId]
    ON [dbo].[OrderItems]([OrderId] ASC);


GO
PRINT N'Creating Index [dbo].[OrderItems].[IX_OrderItems_ProductId]...';


GO
CREATE NONCLUSTERED INDEX [IX_OrderItems_ProductId]
    ON [dbo].[OrderItems]([ProductId] ASC) WHERE ([ProductId] IS NOT NULL);


GO
PRINT N'Creating Table [dbo].[Orders]...';


GO
CREATE TABLE [dbo].[Orders] (
    [OrderId]           INT             IDENTITY (1, 1) NOT NULL,
    [OrderNumber]       NVARCHAR (20)   NOT NULL,
    [UserId]            INT             NULL,
    [CustomerName]      NVARCHAR (100)  NOT NULL,
    [CustomerEmail]     NVARCHAR (256)  NOT NULL,
    [CustomerPhone]     NVARCHAR (16)   NOT NULL,
    [OrderDate]         DATETIME2 (0)   NOT NULL,
    [Status]            NVARCHAR (20)   NOT NULL,
    [PaymentMethodId]   INT             NOT NULL,
    [DeliveryAddressId] INT             NULL,
    [DeliveryAddress]   NVARCHAR (300)  NOT NULL,
    [DeliverySlot]      NVARCHAR (10)   NULL,
    [Subtotal]          DECIMAL (10, 2) NOT NULL,
    [DeliveryCharge]    DECIMAL (10, 2) NOT NULL,
    [Discount]          DECIMAL (10, 2) NOT NULL,
    [TotalAmount]       DECIMAL (10, 2) NOT NULL,
    [CreatedDate]       DATETIME2 (0)   NOT NULL,
    [ModifiedDate]      DATETIME2 (0)   NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY CLUSTERED ([OrderId] ASC),
    CONSTRAINT [UQ_Orders_OrderNumber] UNIQUE NONCLUSTERED ([OrderNumber] ASC)
);


GO
PRINT N'Creating Index [dbo].[Orders].[IX_Orders_CustomerEmail]...';


GO
CREATE NONCLUSTERED INDEX [IX_Orders_CustomerEmail]
    ON [dbo].[Orders]([CustomerEmail] ASC)
    INCLUDE([OrderDate], [Status], [TotalAmount]);


GO
PRINT N'Creating Index [dbo].[Orders].[IX_Orders_UserId]...';


GO
CREATE NONCLUSTERED INDEX [IX_Orders_UserId]
    ON [dbo].[Orders]([UserId] ASC);


GO
PRINT N'Creating Index [dbo].[Orders].[IX_Orders_OrderDate]...';


GO
CREATE NONCLUSTERED INDEX [IX_Orders_OrderDate]
    ON [dbo].[Orders]([OrderDate] DESC)
    INCLUDE([Status]);


GO
PRINT N'Creating Table [dbo].[OrderStatusHistory]...';


GO
CREATE TABLE [dbo].[OrderStatusHistory] (
    [OrderStatusHistoryId] INT            IDENTITY (1, 1) NOT NULL,
    [OrderId]              INT            NOT NULL,
    [Status]               NVARCHAR (20)  NOT NULL,
    [Note]                 NVARCHAR (200) NULL,
    [ChangedDate]          DATETIME2 (0)  NOT NULL,
    [ChangedByAdminUserId] INT            NULL,
    CONSTRAINT [PK_OrderStatusHistory] PRIMARY KEY CLUSTERED ([OrderStatusHistoryId] ASC)
);


GO
PRINT N'Creating Index [dbo].[OrderStatusHistory].[IX_OrderStatusHistory_OrderId]...';


GO
CREATE NONCLUSTERED INDEX [IX_OrderStatusHistory_OrderId]
    ON [dbo].[OrderStatusHistory]([OrderId] ASC, [ChangedDate] ASC);


GO
PRINT N'Creating Table [dbo].[PasswordResetTokens]...';


GO
CREATE TABLE [dbo].[PasswordResetTokens] (
    [TokenId]     INT            IDENTITY (1, 1) NOT NULL,
    [Email]       NVARCHAR (256) NOT NULL,
    [ExpiresUtc]  DATETIME2 (0)  NOT NULL,
    [Attempts]    INT            NOT NULL,
    [IsVerified]  BIT            NOT NULL,
    [IsUsed]      BIT            NOT NULL,
    [CreatedDate] DATETIME2 (0)  NOT NULL,
    [AccountType] NVARCHAR (5)   NOT NULL,
    [AccountId]   INT            NULL,
    [OtpHash]     NVARCHAR (128) NOT NULL,
    [OtpSalt]     NVARCHAR (32)  NOT NULL,
    [LastSentUtc] DATETIME2 (0)  NOT NULL,
    [SendCount]   INT            NOT NULL,
    [UsedUtc]     DATETIME2 (0)  NULL,
    [IsActive]    BIT            NOT NULL,
    CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY CLUSTERED ([TokenId] ASC)
);


GO
PRINT N'Creating Index [dbo].[PasswordResetTokens].[UX_PasswordResetTokens_OneActive]...';


GO
CREATE UNIQUE NONCLUSTERED INDEX [UX_PasswordResetTokens_OneActive]
    ON [dbo].[PasswordResetTokens]([Email] ASC, [AccountType] ASC) WHERE ([IsActive]=(1));


GO
PRINT N'Creating Index [dbo].[PasswordResetTokens].[IX_PasswordResetTokens_CreatedDate]...';


GO
CREATE NONCLUSTERED INDEX [IX_PasswordResetTokens_CreatedDate]
    ON [dbo].[PasswordResetTokens]([CreatedDate] DESC)
    INCLUDE([Email], [AccountType]);


GO
PRINT N'Creating Index [dbo].[PasswordResetTokens].[IX_PasswordResetTokens_Lookup]...';


GO
CREATE NONCLUSTERED INDEX [IX_PasswordResetTokens_Lookup]
    ON [dbo].[PasswordResetTokens]([Email] ASC, [AccountType] ASC, [IsActive] ASC)
    INCLUDE([ExpiresUtc], [LastSentUtc], [Attempts], [SendCount], [IsUsed], [AccountId]);


GO
PRINT N'Creating Table [dbo].[PaymentMethods]...';


GO
CREATE TABLE [dbo].[PaymentMethods] (
    [PaymentMethodId] INT           IDENTITY (1, 1) NOT NULL,
    [MethodName]      NVARCHAR (50) NOT NULL,
    [IsActive]        BIT           NOT NULL,
    [DisplayOrder]    INT           NOT NULL,
    CONSTRAINT [PK_PaymentMethods] PRIMARY KEY CLUSTERED ([PaymentMethodId] ASC),
    CONSTRAINT [UQ_PaymentMethods_Name] UNIQUE NONCLUSTERED ([MethodName] ASC)
);


GO
PRINT N'Creating Table [dbo].[Payments]...';


GO
CREATE TABLE [dbo].[Payments] (
    [PaymentId]       INT             IDENTITY (1, 1) NOT NULL,
    [TransactionId]   NVARCHAR (40)   NOT NULL,
    [OrderId]         INT             NOT NULL,
    [UserId]          INT             NULL,
    [PaymentMethodId] INT             NOT NULL,
    [Amount]          DECIMAL (10, 2) NOT NULL,
    [Status]          NVARCHAR (10)   NOT NULL,
    [PaidOn]          DATETIME2 (0)   NOT NULL,
    [CreatedDate]     DATETIME2 (0)   NOT NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY CLUSTERED ([PaymentId] ASC),
    CONSTRAINT [UQ_Payments_TransactionId] UNIQUE NONCLUSTERED ([TransactionId] ASC)
);


GO
PRINT N'Creating Index [dbo].[Payments].[IX_Payments_OrderId]...';


GO
CREATE NONCLUSTERED INDEX [IX_Payments_OrderId]
    ON [dbo].[Payments]([OrderId] ASC);


GO
PRINT N'Creating Index [dbo].[Payments].[IX_Payments_PaidOn]...';


GO
CREATE NONCLUSTERED INDEX [IX_Payments_PaidOn]
    ON [dbo].[Payments]([PaidOn] DESC)
    INCLUDE([Status], [Amount]);


GO
PRINT N'Creating Table [dbo].[Products]...';


GO
CREATE TABLE [dbo].[Products] (
    [ProductId]       INT            IDENTITY (49, 1) NOT NULL,
    [Name]            NVARCHAR (60)  NOT NULL,
    [CategoryId]      INT            NOT NULL,
    [Price]           DECIMAL (7, 2) NOT NULL,
    [OldPrice]        DECIMAL (7, 2) NULL,
    [Unit]            NVARCHAR (2)   NOT NULL,
    [StockQuantity]   INT            NOT NULL,
    [ImageUrl]        NVARCHAR (120) NOT NULL,
    [IsOrganic]       BIT            NOT NULL,
    [IsSale]          BIT            NOT NULL,
    [DiscountPercent] TINYINT        NOT NULL,
    [Status]          NVARCHAR (8)   NOT NULL,
    [Popularity]      INT            NOT NULL,
    [Description]     NVARCHAR (300) NOT NULL,
    [CreatedDate]     DATETIME2 (0)  NOT NULL,
    [ModifiedDate]    DATETIME2 (0)  NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY CLUSTERED ([ProductId] ASC)
);


GO
PRINT N'Creating Index [dbo].[Products].[IX_Products_Status]...';


GO
CREATE NONCLUSTERED INDEX [IX_Products_Status]
    ON [dbo].[Products]([Status] ASC)
    INCLUDE([Name], [Price], [Popularity]);


GO
PRINT N'Creating Index [dbo].[Products].[IX_Products_CategoryId]...';


GO
CREATE NONCLUSTERED INDEX [IX_Products_CategoryId]
    ON [dbo].[Products]([CategoryId] ASC)
    INCLUDE([Status]);


GO
PRINT N'Creating Table [dbo].[StoreSettings]...';


GO
CREATE TABLE [dbo].[StoreSettings] (
    [SettingKey]   NVARCHAR (50)  NOT NULL,
    [SettingValue] NVARCHAR (100) NOT NULL,
    [Description]  NVARCHAR (200) NULL,
    [ModifiedDate] DATETIME2 (0)  NOT NULL,
    CONSTRAINT [PK_StoreSettings] PRIMARY KEY CLUSTERED ([SettingKey] ASC)
);


GO
PRINT N'Creating Table [dbo].[Users]...';


GO
CREATE TABLE [dbo].[Users] (
    [UserId]           INT            IDENTITY (1, 1) NOT NULL,
    [Email]            NVARCHAR (256) NOT NULL,
    [PasswordHash]     NVARCHAR (256) NOT NULL,
    [PasswordSalt]     NVARCHAR (64)  NULL,
    [FullName]         NVARCHAR (100) NOT NULL,
    [FirstName]        NVARCHAR (50)  NOT NULL,
    [LastName]         NVARCHAR (50)  NULL,
    [Mobile]           NVARCHAR (10)  NOT NULL,
    [AddressLine]      NVARCHAR (250) NULL,
    [City]             NVARCHAR (50)  NULL,
    [State]            NVARCHAR (50)  NULL,
    [Pincode]          CHAR (6)       NULL,
    [ProfilePhotoPath] NVARCHAR (120) NULL,
    [IsActive]         BIT            NOT NULL,
    [CreatedDate]      DATETIME2 (0)  NOT NULL,
    [ModifiedDate]     DATETIME2 (0)  NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([UserId] ASC),
    CONSTRAINT [UQ_Users_Email] UNIQUE NONCLUSTERED ([Email] ASC)
);


GO
PRINT N'Creating Table [dbo].[WishlistItems]...';


GO
CREATE TABLE [dbo].[WishlistItems] (
    [WishlistItemId] INT           IDENTITY (1, 1) NOT NULL,
    [UserId]         INT           NOT NULL,
    [ProductId]      INT           NOT NULL,
    [AddedDate]      DATETIME2 (0) NOT NULL,
    CONSTRAINT [PK_WishlistItems] PRIMARY KEY CLUSTERED ([WishlistItemId] ASC),
    CONSTRAINT [UQ_WishlistItems_UserProduct] UNIQUE NONCLUSTERED ([UserId] ASC, [ProductId] ASC)
);


GO
PRINT N'Creating Default Constraint [dbo].[DF_Addresses_Type]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [DF_Addresses_Type] DEFAULT (N'Home') FOR [AddressType];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Addresses_IsDefault]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [DF_Addresses_IsDefault] DEFAULT ((0)) FOR [IsDefault];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Addresses_IsActive]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [DF_Addresses_IsActive] DEFAULT ((1)) FOR [IsActive];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Addresses_Country]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [DF_Addresses_Country] DEFAULT (N'+91') FOR [CountryCode];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Addresses_Created]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [DF_Addresses_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_AdminUsers_Language]...';


GO
ALTER TABLE [dbo].[AdminUsers]
    ADD CONSTRAINT [DF_AdminUsers_Language] DEFAULT (N'en') FOR [Language];


GO
PRINT N'Creating Default Constraint [dbo].[DF_AdminUsers_IsActive]...';


GO
ALTER TABLE [dbo].[AdminUsers]
    ADD CONSTRAINT [DF_AdminUsers_IsActive] DEFAULT ((1)) FOR [IsActive];


GO
PRINT N'Creating Default Constraint [dbo].[DF_AdminUsers_EmailNotif]...';


GO
ALTER TABLE [dbo].[AdminUsers]
    ADD CONSTRAINT [DF_AdminUsers_EmailNotif] DEFAULT ((1)) FOR [EmailNotifications];


GO
PRINT N'Creating Default Constraint [dbo].[DF_AdminUsers_Created]...';


GO
ALTER TABLE [dbo].[AdminUsers]
    ADD CONSTRAINT [DF_AdminUsers_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_AdminUsers_Sms]...';


GO
ALTER TABLE [dbo].[AdminUsers]
    ADD CONSTRAINT [DF_AdminUsers_Sms] DEFAULT ((0)) FOR [SmsAlerts];


GO
PRINT N'Creating Default Constraint [dbo].[DF_CartItems_Quantity]...';


GO
ALTER TABLE [dbo].[CartItems]
    ADD CONSTRAINT [DF_CartItems_Quantity] DEFAULT ((1)) FOR [Quantity];


GO
PRINT N'Creating Default Constraint [dbo].[DF_CartItems_Added]...';


GO
ALTER TABLE [dbo].[CartItems]
    ADD CONSTRAINT [DF_CartItems_Added] DEFAULT (sysutcdatetime()) FOR [AddedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Carts_Created]...';


GO
ALTER TABLE [dbo].[Carts]
    ADD CONSTRAINT [DF_Carts_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Categories_Status]...';


GO
ALTER TABLE [dbo].[Categories]
    ADD CONSTRAINT [DF_Categories_Status] DEFAULT (N'Active') FOR [Status];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Categories_Created]...';


GO
ALTER TABLE [dbo].[Categories]
    ADD CONSTRAINT [DF_Categories_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Orders_Status]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [DF_Orders_Status] DEFAULT (N'Pending') FOR [Status];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Orders_Date]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [DF_Orders_Date] DEFAULT (sysutcdatetime()) FOR [OrderDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Orders_Created]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [DF_Orders_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Orders_Discount]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [DF_Orders_Discount] DEFAULT ((0)) FOR [Discount];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Orders_Delivery]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [DF_Orders_Delivery] DEFAULT ((0)) FOR [DeliveryCharge];


GO
PRINT N'Creating Default Constraint [dbo].[DF_OrderStatusHistory_Changed]...';


GO
ALTER TABLE [dbo].[OrderStatusHistory]
    ADD CONSTRAINT [DF_OrderStatusHistory_Changed] DEFAULT (sysutcdatetime()) FOR [ChangedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PasswordResetTokens_Used]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [DF_PasswordResetTokens_Used] DEFAULT ((0)) FOR [IsUsed];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PasswordResetTokens_Crt]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [DF_PasswordResetTokens_Crt] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PasswordResetTokens_SendCount]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [DF_PasswordResetTokens_SendCount] DEFAULT ((1)) FOR [SendCount];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PasswordResetTokens_Ver]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [DF_PasswordResetTokens_Ver] DEFAULT ((0)) FOR [IsVerified];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PasswordResetTokens_Att]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [DF_PasswordResetTokens_Att] DEFAULT ((0)) FOR [Attempts];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PasswordResetTokens_IsActive]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [DF_PasswordResetTokens_IsActive] DEFAULT ((1)) FOR [IsActive];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PaymentMethods_IsActive]...';


GO
ALTER TABLE [dbo].[PaymentMethods]
    ADD CONSTRAINT [DF_PaymentMethods_IsActive] DEFAULT ((1)) FOR [IsActive];


GO
PRINT N'Creating Default Constraint [dbo].[DF_PaymentMethods_Order]...';


GO
ALTER TABLE [dbo].[PaymentMethods]
    ADD CONSTRAINT [DF_PaymentMethods_Order] DEFAULT ((0)) FOR [DisplayOrder];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Payments_Created]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [DF_Payments_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Payments_Status]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [DF_Payments_Status] DEFAULT (N'Pending') FOR [Status];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Popularity]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Popularity] DEFAULT ((80)) FOR [Popularity];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Status]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Status] DEFAULT (N'Active') FOR [Status];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Created]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_OldPrice]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_OldPrice] DEFAULT (NULL) FOR [OldPrice];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Stock]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Stock] DEFAULT ((0)) FOR [StockQuantity];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Sale]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Sale] DEFAULT ((0)) FOR [IsSale];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Discount]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Discount] DEFAULT ((0)) FOR [DiscountPercent];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Products_Organic]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [DF_Products_Organic] DEFAULT ((0)) FOR [IsOrganic];


GO
PRINT N'Creating Default Constraint [dbo].[DF_StoreSettings_Modified]...';


GO
ALTER TABLE [dbo].[StoreSettings]
    ADD CONSTRAINT [DF_StoreSettings_Modified] DEFAULT (sysutcdatetime()) FOR [ModifiedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Users_Created]...';


GO
ALTER TABLE [dbo].[Users]
    ADD CONSTRAINT [DF_Users_Created] DEFAULT (sysutcdatetime()) FOR [CreatedDate];


GO
PRINT N'Creating Default Constraint [dbo].[DF_Users_IsActive]...';


GO
ALTER TABLE [dbo].[Users]
    ADD CONSTRAINT [DF_Users_IsActive] DEFAULT ((1)) FOR [IsActive];


GO
PRINT N'Creating Default Constraint [dbo].[DF_WishlistItems_Added]...';


GO
ALTER TABLE [dbo].[WishlistItems]
    ADD CONSTRAINT [DF_WishlistItems_Added] DEFAULT (sysutcdatetime()) FOR [AddedDate];


GO
PRINT N'Creating Foreign Key [dbo].[FK_Addresses_Users]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [FK_Addresses_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE;


GO
PRINT N'Creating Foreign Key [dbo].[FK_CartItems_Carts]...';


GO
ALTER TABLE [dbo].[CartItems]
    ADD CONSTRAINT [FK_CartItems_Carts] FOREIGN KEY ([CartId]) REFERENCES [dbo].[Carts] ([CartId]) ON DELETE CASCADE;


GO
PRINT N'Creating Foreign Key [dbo].[FK_CartItems_Products]...';


GO
ALTER TABLE [dbo].[CartItems]
    ADD CONSTRAINT [FK_CartItems_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_Carts_Users]...';


GO
ALTER TABLE [dbo].[Carts]
    ADD CONSTRAINT [FK_Carts_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE;


GO
PRINT N'Creating Foreign Key [dbo].[FK_OrderItems_Products]...';


GO
ALTER TABLE [dbo].[OrderItems]
    ADD CONSTRAINT [FK_OrderItems_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_OrderItems_Orders]...';


GO
ALTER TABLE [dbo].[OrderItems]
    ADD CONSTRAINT [FK_OrderItems_Orders] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE CASCADE;


GO
PRINT N'Creating Foreign Key [dbo].[FK_Orders_PaymentMethods]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [FK_Orders_PaymentMethods] FOREIGN KEY ([PaymentMethodId]) REFERENCES [dbo].[PaymentMethods] ([PaymentMethodId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_Orders_Users]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [FK_Orders_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([UserId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_Orders_Addresses]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [FK_Orders_Addresses] FOREIGN KEY ([DeliveryAddressId]) REFERENCES [dbo].[Addresses] ([AddressId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_OrderStatusHistory_Admin]...';


GO
ALTER TABLE [dbo].[OrderStatusHistory]
    ADD CONSTRAINT [FK_OrderStatusHistory_Admin] FOREIGN KEY ([ChangedByAdminUserId]) REFERENCES [dbo].[AdminUsers] ([AdminUserId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_OrderStatusHistory_Orders]...';


GO
ALTER TABLE [dbo].[OrderStatusHistory]
    ADD CONSTRAINT [FK_OrderStatusHistory_Orders] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE CASCADE;


GO
PRINT N'Creating Foreign Key [dbo].[FK_Payments_Orders]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [FK_Payments_Orders] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([OrderId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_Payments_Users]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [FK_Payments_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([UserId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_Payments_PaymentMethods]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [FK_Payments_PaymentMethods] FOREIGN KEY ([PaymentMethodId]) REFERENCES [dbo].[PaymentMethods] ([PaymentMethodId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_Products_Categories]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [FK_Products_Categories] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([CategoryId]);


GO
PRINT N'Creating Foreign Key [dbo].[FK_WishlistItems_Users]...';


GO
ALTER TABLE [dbo].[WishlistItems]
    ADD CONSTRAINT [FK_WishlistItems_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE;


GO
PRINT N'Creating Foreign Key [dbo].[FK_WishlistItems_Products]...';


GO
ALTER TABLE [dbo].[WishlistItems]
    ADD CONSTRAINT [FK_WishlistItems_Products] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Products] ([ProductId]);


GO
PRINT N'Creating Check Constraint [dbo].[CK_Addresses_Type]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [CK_Addresses_Type] CHECK ([AddressType]=N'Other' OR [AddressType]=N'Office' OR [AddressType]=N'Home');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Addresses_Pincode]...';


GO
ALTER TABLE [dbo].[Addresses]
    ADD CONSTRAINT [CK_Addresses_Pincode] CHECK ([Pincode] like N'[1-9][0-9][0-9][0-9][0-9][0-9]');


GO
PRINT N'Creating Check Constraint [dbo].[CK_AdminUsers_Language]...';


GO
ALTER TABLE [dbo].[AdminUsers]
    ADD CONSTRAINT [CK_AdminUsers_Language] CHECK ([Language]=N'gu' OR [Language]=N'hi' OR [Language]=N'en');


GO
PRINT N'Creating Check Constraint [dbo].[CK_CartItems_Quantity]...';


GO
ALTER TABLE [dbo].[CartItems]
    ADD CONSTRAINT [CK_CartItems_Quantity] CHECK ([Quantity]>=(1) AND [Quantity]<=(10));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Categories_Status]...';


GO
ALTER TABLE [dbo].[Categories]
    ADD CONSTRAINT [CK_Categories_Status] CHECK ([Status]=N'Inactive' OR [Status]=N'Active');


GO
PRINT N'Creating Check Constraint [dbo].[CK_OrderItems_Price]...';


GO
ALTER TABLE [dbo].[OrderItems]
    ADD CONSTRAINT [CK_OrderItems_Price] CHECK ([Price]>=(0));


GO
PRINT N'Creating Check Constraint [dbo].[CK_OrderItems_Quantity]...';


GO
ALTER TABLE [dbo].[OrderItems]
    ADD CONSTRAINT [CK_OrderItems_Quantity] CHECK ([Quantity]>(0));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Orders_Slot]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [CK_Orders_Slot] CHECK ([DeliverySlot] IS NULL OR ([DeliverySlot]=N'Evening' OR [DeliverySlot]=N'Morning'));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Orders_Status]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [CK_Orders_Status] CHECK ([Status]=N'Cancelled' OR [Status]=N'Delivered' OR [Status]=N'Out for Delivery' OR [Status]=N'Confirmed' OR [Status]=N'Pending');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Orders_TotalArithmetic]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [CK_Orders_TotalArithmetic] CHECK ([TotalAmount]=(([Subtotal]+[DeliveryCharge])-[Discount]));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Orders_Money]...';


GO
ALTER TABLE [dbo].[Orders]
    ADD CONSTRAINT [CK_Orders_Money] CHECK ([Subtotal]>=(0) AND [DeliveryCharge]>=(0) AND [Discount]>=(0) AND [TotalAmount]>=(0));


GO
PRINT N'Creating Check Constraint [dbo].[CK_OrderStatusHistory_Status]...';


GO
ALTER TABLE [dbo].[OrderStatusHistory]
    ADD CONSTRAINT [CK_OrderStatusHistory_Status] CHECK ([Status]=N'Cancelled' OR [Status]=N'Delivered' OR [Status]=N'Out for Delivery' OR [Status]=N'Confirmed' OR [Status]=N'Pending');


GO
PRINT N'Creating Check Constraint [dbo].[CK_PasswordResetTokens_UsedUtc]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [CK_PasswordResetTokens_UsedUtc] CHECK ([IsUsed]=(1) AND [UsedUtc] IS NOT NULL OR [IsUsed]=(0) AND [UsedUtc] IS NULL);


GO
PRINT N'Creating Check Constraint [dbo].[CK_PasswordResetTokens_Expiry]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [CK_PasswordResetTokens_Expiry] CHECK ([ExpiresUtc]>[CreatedDate]);


GO
PRINT N'Creating Check Constraint [dbo].[CK_PasswordResetTokens_AccountType]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [CK_PasswordResetTokens_AccountType] CHECK ([AccountType]=N'Admin' OR [AccountType]=N'User');


GO
PRINT N'Creating Check Constraint [dbo].[CK_PasswordResetTokens_SendCount]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [CK_PasswordResetTokens_SendCount] CHECK ([SendCount]>=(1) AND [SendCount]<=(5));


GO
PRINT N'Creating Check Constraint [dbo].[CK_PasswordResetTokens_Att]...';


GO
ALTER TABLE [dbo].[PasswordResetTokens]
    ADD CONSTRAINT [CK_PasswordResetTokens_Att] CHECK ([Attempts]>=(0) AND [Attempts]<=(5));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Payments_Status]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [CK_Payments_Status] CHECK ([Status]=N'Refunded' OR [Status]=N'Pending' OR [Status]=N'Completed');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Payments_Amount]...';


GO
ALTER TABLE [dbo].[Payments]
    ADD CONSTRAINT [CK_Payments_Amount] CHECK ([Amount]>=(0));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_Unit]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_Unit] CHECK ([Unit]=N'GM' OR [Unit]=N'KG');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_ImageUrl]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_ImageUrl] CHECK ([ImageUrl] like N'Content/Images/%.%');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_Discount]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_Discount] CHECK ([DiscountPercent]>=(0) AND [DiscountPercent]<=(100));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_Price]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_Price] CHECK ([Price]>=(1) AND [Price]<=(99999));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_OldPrice]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_OldPrice] CHECK ([OldPrice] IS NULL OR [OldPrice]>=(1) AND [OldPrice]<=(99999));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_Stock]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_Stock] CHECK ([StockQuantity]>=(0) AND [StockQuantity]<=(99999));


GO
PRINT N'Creating Check Constraint [dbo].[CK_Products_Status]...';


GO
ALTER TABLE [dbo].[Products]
    ADD CONSTRAINT [CK_Products_Status] CHECK ([Status]=N'Inactive' OR [Status]=N'Active');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Users_Mobile]...';


GO
ALTER TABLE [dbo].[Users]
    ADD CONSTRAINT [CK_Users_Mobile] CHECK ([Mobile] like N'[6-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]');


GO
PRINT N'Creating Check Constraint [dbo].[CK_Users_Pincode]...';


GO
ALTER TABLE [dbo].[Users]
    ADD CONSTRAINT [CK_Users_Pincode] CHECK ([Pincode] IS NULL OR [Pincode] like N'[1-9][0-9][0-9][0-9][0-9][0-9]');


GO

