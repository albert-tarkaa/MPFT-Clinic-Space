-- Least-privilege login for the application. sa is used for setup and migrations only, never by the app.
-- $(APP_PASSWORD) is a sqlcmd variable supplied by run-init.sh.
SET NOCOUNT ON;
GO
USE master;
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'clinicspace_app')
    CREATE LOGIN clinicspace_app WITH PASSWORD = N'$(APP_PASSWORD)', CHECK_POLICY = ON;
GO
USE ClinicSpace;
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'clinicspace_app')
    CREATE USER clinicspace_app FOR LOGIN clinicspace_app;
GO
GRANT SELECT ON SCHEMA::dbo TO clinicspace_app;   -- read everything
GO