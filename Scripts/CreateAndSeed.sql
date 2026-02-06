-- SSMS 22 / SQL Server
-- Creates and seeds a simple restaurant ARM database

IF DB_ID(N'restaurant_arm') IS NULL
BEGIN
    CREATE DATABASE restaurant_arm;
END
GO

USE restaurant_arm;
GO

-- Drop in dependency order (dev-only)
IF OBJECT_ID(N'dbo.reservation_tables', N'U') IS NOT NULL DROP TABLE dbo.reservation_tables;
IF OBJECT_ID(N'dbo.reservations', N'U') IS NOT NULL DROP TABLE dbo.reservations;
IF OBJECT_ID(N'dbo.users', N'U') IS NOT NULL DROP TABLE dbo.users;
IF OBJECT_ID(N'dbo.employees', N'U') IS NOT NULL DROP TABLE dbo.employees;
IF OBJECT_ID(N'dbo.positions', N'U') IS NOT NULL DROP TABLE dbo.positions;
IF OBJECT_ID(N'dbo.clients', N'U') IS NOT NULL DROP TABLE dbo.clients;
IF OBJECT_ID(N'dbo.reservation_types', N'U') IS NOT NULL DROP TABLE dbo.reservation_types;
IF OBJECT_ID(N'dbo.reservation_statuses', N'U') IS NOT NULL DROP TABLE dbo.reservation_statuses;
IF OBJECT_ID(N'dbo.tables', N'U') IS NOT NULL DROP TABLE dbo.tables;
IF OBJECT_ID(N'dbo.dining_areas', N'U') IS NOT NULL DROP TABLE dbo.dining_areas;
IF OBJECT_ID(N'dbo.dining_area_types', N'U') IS NOT NULL DROP TABLE dbo.dining_area_types;
GO

CREATE TABLE dbo.dining_area_types
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_dining_area_types PRIMARY KEY,
    code NVARCHAR(32) NOT NULL CONSTRAINT uq_dining_area_types_code UNIQUE,
    title NVARCHAR(128) NOT NULL
);

CREATE TABLE dbo.dining_areas
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_dining_areas PRIMARY KEY,
    area_type_id BIGINT NOT NULL,
    name NVARCHAR(128) NOT NULL,
    is_smoking_allowed BIT NOT NULL CONSTRAINT df_dining_areas_smoking DEFAULT(0),
    is_active BIT NOT NULL CONSTRAINT df_dining_areas_active DEFAULT(1),
    created_at DATETIME2 NOT NULL CONSTRAINT df_dining_areas_created DEFAULT (SYSUTCDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT df_dining_areas_updated DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT fk_dining_areas_area_type FOREIGN KEY (area_type_id) REFERENCES dbo.dining_area_types(id)
);

CREATE TABLE dbo.tables
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_tables PRIMARY KEY,
    dining_area_id BIGINT NOT NULL,
    label NVARCHAR(32) NOT NULL,
    capacity_min INT NOT NULL,
    capacity_max INT NOT NULL,
    is_active BIT NOT NULL CONSTRAINT df_tables_active DEFAULT(1),
    created_at DATETIME2 NOT NULL CONSTRAINT df_tables_created DEFAULT (SYSUTCDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT df_tables_updated DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT fk_tables_area FOREIGN KEY (dining_area_id) REFERENCES dbo.dining_areas(id)
);
CREATE INDEX ix_tables_area ON dbo.tables(dining_area_id);

CREATE TABLE dbo.reservation_statuses
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_reservation_statuses PRIMARY KEY,
    code NVARCHAR(32) NOT NULL CONSTRAINT uq_reservation_statuses_code UNIQUE,
    title NVARCHAR(128) NOT NULL
);

CREATE TABLE dbo.reservation_types
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_reservation_types PRIMARY KEY,
    code NVARCHAR(32) NOT NULL CONSTRAINT uq_reservation_types_code UNIQUE,
    title NVARCHAR(128) NOT NULL
);

CREATE TABLE dbo.clients
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_clients PRIMARY KEY,
    client_type NVARCHAR(16) NOT NULL CONSTRAINT df_clients_type DEFAULT(N'PERSON'), -- PERSON|COMPANY
    name NVARCHAR(128) NOT NULL,
    phone_e164 NVARCHAR(32) NULL,
    email NVARCHAR(256) NULL,
    note NVARCHAR(4000) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT df_clients_created DEFAULT (SYSUTCDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT df_clients_updated DEFAULT (SYSUTCDATETIME())
);
CREATE UNIQUE INDEX uq_clients_phone ON dbo.clients(phone_e164) WHERE phone_e164 IS NOT NULL;

CREATE TABLE dbo.positions
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_positions PRIMARY KEY,
    code NVARCHAR(32) NOT NULL CONSTRAINT uq_positions_code UNIQUE,
    title NVARCHAR(128) NOT NULL
);

CREATE TABLE dbo.employees
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_employees PRIMARY KEY,
    position_id BIGINT NOT NULL,
    full_name NVARCHAR(128) NOT NULL,
    phone_e164 NVARCHAR(32) NULL,
    hired_at DATETIME2 NULL,
    fired_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT df_employees_created DEFAULT (SYSUTCDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT df_employees_updated DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT fk_employees_pos FOREIGN KEY (position_id) REFERENCES dbo.positions(id)
);

CREATE TABLE dbo.users
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_users PRIMARY KEY,
    login NVARCHAR(64) NOT NULL CONSTRAINT uq_users_login UNIQUE,
    password_hash NVARCHAR(256) NOT NULL,
    is_active BIT NOT NULL CONSTRAINT df_users_active DEFAULT(1),
    employee_id BIGINT NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT df_users_created DEFAULT (SYSUTCDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT df_users_updated DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT fk_users_emp FOREIGN KEY (employee_id) REFERENCES dbo.employees(id)
);

CREATE TABLE dbo.reservations
(
    id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT pk_reservations PRIMARY KEY,
    client_id BIGINT NOT NULL,
    reservation_type_id BIGINT NOT NULL,
    status_id BIGINT NOT NULL,
    dining_area_id BIGINT NULL, -- only for AREA_FULL
    start_at DATETIME2 NOT NULL,
    end_at DATETIME2 NOT NULL,
    party_size INT NOT NULL,
    comment NVARCHAR(4000) NULL,
    created_by_user_id BIGINT NOT NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT df_res_created DEFAULT (SYSUTCDATETIME()),
    updated_at DATETIME2 NOT NULL CONSTRAINT df_res_updated DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT fk_res_client FOREIGN KEY (client_id) REFERENCES dbo.clients(id),
    CONSTRAINT fk_res_type FOREIGN KEY (reservation_type_id) REFERENCES dbo.reservation_types(id),
    CONSTRAINT fk_res_status FOREIGN KEY (status_id) REFERENCES dbo.reservation_statuses(id),
    CONSTRAINT fk_res_area FOREIGN KEY (dining_area_id) REFERENCES dbo.dining_areas(id),
    CONSTRAINT fk_res_created_by FOREIGN KEY (created_by_user_id) REFERENCES dbo.users(id),
    CONSTRAINT ck_res_time CHECK (end_at > start_at)
);
CREATE INDEX ix_res_time ON dbo.reservations(start_at, end_at);
CREATE INDEX ix_res_area_time ON dbo.reservations(dining_area_id, start_at, end_at);

CREATE TABLE dbo.reservation_tables
(
    reservation_id BIGINT NOT NULL,
    table_id BIGINT NOT NULL,
    assigned_at DATETIME2 NOT NULL CONSTRAINT df_res_table_assigned DEFAULT (SYSUTCDATETIME()),
    assigned_by_user_id BIGINT NOT NULL,
    CONSTRAINT pk_reservation_tables PRIMARY KEY (reservation_id, table_id),
    CONSTRAINT fk_res_table_res FOREIGN KEY (reservation_id) REFERENCES dbo.reservations(id),
    CONSTRAINT fk_res_table_table FOREIGN KEY (table_id) REFERENCES dbo.tables(id),
    CONSTRAINT fk_res_table_user FOREIGN KEY (assigned_by_user_id) REFERENCES dbo.users(id)
);
CREATE INDEX ix_res_table_table ON dbo.reservation_tables(table_id);
GO

-- Seed dictionaries
INSERT INTO dbo.dining_area_types(code, title) VALUES
(N'BANQUET', N'Banquet'),
(N'VIP', N'VIP'),
(N'SMOKING', N'Smoking'),
(N'NON_SMOKING', N'Non-smoking');

DECLARE @t_banquet BIGINT = (SELECT id FROM dbo.dining_area_types WHERE code=N'BANQUET');
DECLARE @t_vip BIGINT = (SELECT id FROM dbo.dining_area_types WHERE code=N'VIP');
DECLARE @t_smoking BIGINT = (SELECT id FROM dbo.dining_area_types WHERE code=N'SMOKING');
DECLARE @t_nonsmoking BIGINT = (SELECT id FROM dbo.dining_area_types WHERE code=N'NON_SMOKING');

INSERT INTO dbo.dining_areas(area_type_id, name, is_smoking_allowed, is_active) VALUES
(@t_banquet, N'Banquet Hall', 0, 1),
(@t_vip, N'VIP Room', 0, 1),
(@t_smoking, N'Smoking Hall', 1, 1),
(@t_nonsmoking, N'Main Hall', 0, 1);

DECLARE @a_banquet BIGINT = (SELECT id FROM dbo.dining_areas WHERE name=N'Banquet Hall');
DECLARE @a_vip BIGINT = (SELECT id FROM dbo.dining_areas WHERE name=N'VIP Room');
DECLARE @a_smoking BIGINT = (SELECT id FROM dbo.dining_areas WHERE name=N'Smoking Hall');
DECLARE @a_main BIGINT = (SELECT id FROM dbo.dining_areas WHERE name=N'Main Hall');

-- Tables (label, capacity ranges)
INSERT INTO dbo.tables(dining_area_id, label, capacity_min, capacity_max) VALUES
(@a_main, N'M1', 2, 2),
(@a_main, N'M2', 2, 4),
(@a_main, N'M3', 4, 4),
(@a_main, N'M4', 4, 8),
(@a_main, N'M5', 8, 8),
(@a_smoking, N'S1', 2, 4),
(@a_smoking, N'S2', 4, 8),
(@a_vip, N'V1', 2, 4),
(@a_vip, N'V2', 4, 8),
(@a_banquet, N'B1', 8, 16),
(@a_banquet, N'B2', 8, 16),
(@a_banquet, N'B3', 8, 16);

INSERT INTO dbo.reservation_statuses(code, title) VALUES
(N'NEW', N'New'),
(N'CONFIRMED', N'Confirmed'),
(N'SEATED', N'Seated'),
(N'FINISHED', N'Finished'),
(N'CANCELLED', N'Cancelled');

INSERT INTO dbo.reservation_types(code, title) VALUES
(N'TABLES', N'Tables'),
(N'AREA_FULL', N'Area full rent');

INSERT INTO dbo.clients(client_type, name, phone_e164, email, note) VALUES
(N'PERSON', N'Ivan Petrov', N'+79000000001', N'ivan@example.com', NULL),
(N'PERSON', N'Anna Smirnova', N'+79000000002', N'anna@example.com', NULL),
(N'COMPANY', N'ООО "Roga i Kopyta"', N'+79000001000', N'office@roga.example', N'Corporate client');

INSERT INTO dbo.positions(code, title) VALUES
(N'HOSTESS', N'Hostess'),
(N'ADMIN', N'Administrator');

DECLARE @p_hostess BIGINT = (SELECT id FROM dbo.positions WHERE code=N'HOSTESS');
DECLARE @p_admin BIGINT = (SELECT id FROM dbo.positions WHERE code=N'ADMIN');

INSERT INTO dbo.employees(position_id, full_name, phone_e164, hired_at) VALUES
(@p_hostess, N'Elena Ivanova', N'+79000002000', SYSUTCDATETIME()),
(@p_admin, N'Sergey Orlov', N'+79000002001', SYSUTCDATETIME());

DECLARE @e_hostess BIGINT = (SELECT id FROM dbo.employees WHERE full_name=N'Elena Ivanova');
DECLARE @e_admin BIGINT = (SELECT id FROM dbo.employees WHERE full_name=N'Sergey Orlov');

-- Demo hash values (replace with a real auth later)
INSERT INTO dbo.users(login, password_hash, employee_id) VALUES
(N'hostess', N'demo_hash_hostess', @e_hostess),
(N'admin', N'demo_hash_admin', @e_admin);

DECLARE @u_hostess BIGINT = (SELECT id FROM dbo.users WHERE login=N'hostess');
DECLARE @u_admin BIGINT = (SELECT id FROM dbo.users WHERE login=N'admin');

DECLARE @st_new BIGINT = (SELECT id FROM dbo.reservation_statuses WHERE code=N'NEW');
DECLARE @st_confirmed BIGINT = (SELECT id FROM dbo.reservation_statuses WHERE code=N'CONFIRMED');
DECLARE @rt_tables BIGINT = (SELECT id FROM dbo.reservation_types WHERE code=N'TABLES');
DECLARE @rt_area_full BIGINT = (SELECT id FROM dbo.reservation_types WHERE code=N'AREA_FULL');

DECLARE @c_ivan BIGINT = (SELECT id FROM dbo.clients WHERE name=N'Ivan Petrov');
DECLARE @c_company BIGINT = (SELECT id FROM dbo.clients WHERE name=N'ООО "Roga i Kopyta"');

-- Sample: corporate rents VIP room for a time window (AREA_FULL)
INSERT INTO dbo.reservations(client_id, reservation_type_id, status_id, dining_area_id, start_at, end_at, party_size, comment, created_by_user_id)
VALUES
(@c_company, @rt_area_full, @st_confirmed, @a_vip,
 DATEADD(HOUR, 18, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
 DATEADD(HOUR, 21, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
 16, N'Company event. Full rent VIP.', @u_admin);

-- Sample: person reserves tables in Main Hall (TABLES)
INSERT INTO dbo.reservations(client_id, reservation_type_id, status_id, dining_area_id, start_at, end_at, party_size, comment, created_by_user_id)
VALUES
(@c_ivan, @rt_tables, @st_new, NULL,
 DATEADD(HOUR, 19, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
 DATEADD(HOUR, 20, CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2)),
 4, N'Birthday dinner.', @u_hostess);

DECLARE @res_tables BIGINT = SCOPE_IDENTITY();
DECLARE @table_m2 BIGINT = (SELECT id FROM dbo.tables WHERE label=N'M2');

INSERT INTO dbo.reservation_tables(reservation_id, table_id, assigned_by_user_id)
VALUES
(@res_tables, @table_m2, @u_hostess);
GO

PRINT 'Done. Database restaurant_arm created and seeded.';
