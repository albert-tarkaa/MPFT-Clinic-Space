-- Runs against master. Safe to run repeatedly.
IF DB_ID(N'ClinicSpace') IS NULL
    CREATE DATABASE ClinicSpace;
GO