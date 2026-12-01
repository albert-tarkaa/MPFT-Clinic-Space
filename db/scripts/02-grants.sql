-- Runs AFTER the migrations, because the table has to exist first.
-- The app creates and updates requests. It can never delete anything, and it cannot write to any other table.
GRANT INSERT, UPDATE ON dbo.ClinicalSpaceRequests TO clinicspace_app;
GO