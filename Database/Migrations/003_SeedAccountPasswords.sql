/* ############################################################################
   Sabzify migration 003 - working passwords for the seeded demo accounts
   ----------------------------------------------------------------------------
   Run AFTER 002_StoreSettings.sql:

     sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d Sabzify ^
            -i Database\Migrations\003_SeedAccountPasswords.sql

   WHY THIS EXISTS
   ---------------
   SabzifyDatabase.sql seeds three customers and three administrators with the
   literal '!SET-ME!' in PasswordHash, because the passwords in the old
   AuthHelper.cs were PLAINTEXT and a schema that stores a hash cannot copy them
   across mechanically. '!SET-ME!' is not a parseable hash, so
   PasswordHasher.Verify rejects every password against it: on a freshly seeded
   database those six accounts exist but nobody can sign in to any of them, and
   the application has no other way in.

   This script closes that gap for the DEMO accounts only, using the same six
   passwords the old in-memory AuthHelper used, so the project keeps working
   exactly as it did before the conversion.

   The hashes below were produced by the application's own PasswordHasher
   (PBKDF2-HMAC-SHA256, 100 000 iterations, 128-bit random salt per account) and
   each was verified to round-trip before being pasted here. They are not
   reversible: the plaintext passwords are deliberately NOT written in this file.

     pratik@gmail.com            Pratik@123
     vivek@gmail.com             Vivek@123        <- these are the passwords that
     pratik.nakum@example.com    Password123         were already in the public
     priyanshu@gmail.com         Priyanshu@123       repository, in AuthHelper.cs
     admin@sabzify.com           Admin@123
     admin@gmail.com             Admin@123

   ############################################################################
   THESE ARE DEMO CREDENTIALS. Before this site is exposed to anyone, change
   every one of them through the application's own profile and password-reset
   screens, or delete the accounts. The list above is in the Git history of
   AuthHelper.cs, so treat all six as public knowledge.
   ############################################################################

   SAFETY
   ------
   Every UPDATE is filtered on PasswordHash = N'!SET-ME!'. An account whose
   password has already been set - by this script, by an administrator, or
   through the reset flow - is matched by nothing and left completely alone. The
   script is therefore repeatable, and re-running it can never revert a changed
   password back to its demo value.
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

PRINT N'--- 003_SeedAccountPasswords ---';
GO

/* --- Customers ---------------------------------------------------------- */
DECLARE @users TABLE
(
    Email        NVARCHAR(256) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL PRIMARY KEY,
    PasswordHash NVARCHAR(256) NOT NULL,
    PasswordSalt NVARCHAR(64)  NOT NULL
);

INSERT @users (Email, PasswordHash, PasswordSalt) VALUES
    (N'pratik@gmail.com',
     N'PBKDF2-SHA256$100000$lgzibEN9BuY+6Fic1Z6JOy81Wz0F9i8J0cYhIK67pQU=',
     N'JNrpqTK0zqZEnWOVGLCB7g=='),
    (N'vivek@gmail.com',
     N'PBKDF2-SHA256$100000$hovXhKTYwVHsBPN34OBn2uJ1+pr2XtWtd37EFAt2cp4=',
     N'oh8VZDMEGXWlJRu1ZNKINg=='),
    (N'pratik.nakum@example.com',
     N'PBKDF2-SHA256$100000$uZtePtKPHSwjTeIr7ZEz4M2JkDtVJzjxFWesVfzBIAc=',
     N'TMCV1zgdugHsgS4TcYIoFQ==');

UPDATE  u
SET     u.PasswordHash = s.PasswordHash,
        u.PasswordSalt = s.PasswordSalt,
        u.ModifiedDate = SYSUTCDATETIME()
FROM    dbo.Users u
JOIN    @users s ON s.Email = u.Email
WHERE   u.PasswordHash = N'!SET-ME!';

PRINT N'Customers given a working password: ' + CAST(@@ROWCOUNT AS NVARCHAR(10));
GO

/* --- Administrators ----------------------------------------------------- */
DECLARE @admins TABLE
(
    Email        NVARCHAR(256) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL PRIMARY KEY,
    PasswordHash NVARCHAR(256) NOT NULL,
    PasswordSalt NVARCHAR(64)  NOT NULL
);

INSERT @admins (Email, PasswordHash, PasswordSalt) VALUES
    (N'priyanshu@gmail.com',
     N'PBKDF2-SHA256$100000$DnILI7QCjlz7bEXW5AIozFVR3C/0NLV+JGPKQg5EYTY=',
     N'MzhXn1hvWGpBl1iMnZOWKA=='),
    (N'admin@sabzify.com',
     N'PBKDF2-SHA256$100000$zosqBJGeQIy9DpkYZ0BnK5Xcbc78sppHVgI5pJhrqI8=',
     N'kk/0uRvMQQBYHqmhoYh30w=='),
    (N'admin@gmail.com',
     N'PBKDF2-SHA256$100000$uwdKUVW2rKbhBURUAHNIBUASaZHHHogQzPMO5qasi5E=',
     N'b1rlT0D9U6HGGVsDXzlCUQ==');

UPDATE  a
SET     a.PasswordHash = s.PasswordHash,
        a.PasswordSalt = s.PasswordSalt,
        -- EditProfile had "Priyanshu kateshiya" hardcoded in its markup with
        -- nowhere to save it. Seeding a name here means the admin header and
        -- avatar have something real to show from the first sign-in.
        a.FullName     = ISNULL(a.FullName,
                                CASE a.Email
                                     WHEN N'priyanshu@gmail.com' THEN N'Priyanshu Kateshiya'
                                     ELSE N'Sabzify Administrator'
                                END),
        a.ModifiedDate = SYSUTCDATETIME()
FROM    dbo.AdminUsers a
JOIN    @admins s ON s.Email = a.Email
WHERE   a.PasswordHash = N'!SET-ME!';

PRINT N'Administrators given a working password: ' + CAST(@@ROWCOUNT AS NVARCHAR(10));
GO

/* --- Report what is left without one ------------------------------------- */
PRINT N'';

SELECT  AccountType = CAST('Customer' COLLATE DATABASE_DEFAULT AS NVARCHAR(14)),
        Email       = CAST(Email COLLATE DATABASE_DEFAULT AS NVARCHAR(40)),
        PasswordSet = CASE WHEN PasswordHash = N'!SET-ME!' THEN 'NO' ELSE 'yes' END
FROM    dbo.Users
UNION ALL
SELECT  CAST('Administrator' COLLATE DATABASE_DEFAULT AS NVARCHAR(14)),
        CAST(Email COLLATE DATABASE_DEFAULT AS NVARCHAR(40)),
        CASE WHEN PasswordHash = N'!SET-ME!' THEN 'NO' ELSE 'yes' END
FROM    dbo.AdminUsers
ORDER BY AccountType, Email;
GO

PRINT N'--- 003_SeedAccountPasswords complete ---';
GO

SET NOEXEC OFF;
GO
