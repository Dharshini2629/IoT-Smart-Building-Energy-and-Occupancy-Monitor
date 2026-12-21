-- IoT SMART BUILDING ENERGY AND OCCUPANCY MONITOR
-- SPRINT 1 - DATABASE IMPLEMENTATION

-- DATABASE CREATION
IF DB_ID(N'IoTSmartBuildingDB') IS NULL
BEGIN
    CREATE DATABASE IoTSmartBuildingDB;
END;
GO

USE IoTSmartBuildingDB
GO

-- 1. CREATE TABLES
-- BUILDING TABLE
CREATE TABLE Building (
    BuildingId INT IDENTITY(1,1) PRIMARY KEY,
    BuildingName VARCHAR(100) NOT NULL,
    Address VARCHAR(200) NOT NULL,
    City VARCHAR(50),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Building_Name_Address UNIQUE (BuildingName, Address)
)

-- ZONE TABLE
CREATE TABLE Zone (
    ZoneId INT IDENTITY(1,1) PRIMARY KEY,
    BuildingId INT NOT NULL REFERENCES Building(BuildingId),
    ZoneName VARCHAR(100) NOT NULL,
    FloorNumber INT,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Zone_Building UNIQUE(BuildingId, ZoneName),
    CONSTRAINT CK_Zone_FloorNumber CHECK (FloorNumber IS NULL OR FloorNumber >= 0)
)

-- TECHNICIAN TABLE
CREATE TABLE Technician (
    TechnicianId INT IDENTITY(1,1) PRIMARY KEY,
    TechnicianName VARCHAR(100) NOT NULL,
    Email VARCHAR(100) NOT NULL UNIQUE,
    Phone VARCHAR(15),
    Specialization VARCHAR(100),
    TechnicianStatus VARCHAR(20) NOT NULL DEFAULT 'Active'
)

-- DEVICE TABLE
CREATE TABLE Device (
    DeviceId INT IDENTITY(1,1) PRIMARY KEY,
    ZoneId INT NOT NULL REFERENCES Zone(ZoneId),
    DeviceName VARCHAR(100) NOT NULL,
    DeviceType VARCHAR(50) NOT NULL,
    SerialNumber VARCHAR(100) NOT NULL UNIQUE,
    DeviceStatus VARCHAR(20) NOT NULL DEFAULT 'Online',
    InstallationDate DATE,
    CONSTRAINT CK_Device_Type CHECK (DeviceType IN ('Power', 'Temperature')),
    CONSTRAINT CK_Device_Status CHECK (DeviceStatus IN ('Online', 'Offline'))
)

-- THRESHOLD RULE TABLE
CREATE TABLE ThresholdRule (
    RuleId INT IDENTITY(1,1) PRIMARY KEY,
    RuleName VARCHAR(100) NOT NULL,
    MetricType VARCHAR(50) NOT NULL,
    MinimumValue DECIMAL(10,2),
    MaximumValue DECIMAL(10,2),
    Unit VARCHAR(20) NOT NULL,
    RuleStatus VARCHAR(20) NOT NULL DEFAULT 'Active',
    CONSTRAINT CK_ThresholdRule_MinMax CHECK (MinimumValue IS NULL OR MaximumValue IS NULL OR MinimumValue <= MaximumValue)
)

-- DEVICE THRESHOLD RULE TABLE
CREATE TABLE DeviceThresholdRule (
    DeviceId INT NOT NULL REFERENCES Device(DeviceId),
    RuleId INT NOT NULL REFERENCES ThresholdRule(RuleId),
    AssignedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    PRIMARY KEY(DeviceId, RuleId)
)

-- READING TABLE
CREATE TABLE Reading (
    ReadingId INT IDENTITY(1,1) PRIMARY KEY,
    DeviceId INT NOT NULL REFERENCES Device(DeviceId),
    ReadingValue DECIMAL(12,2) NOT NULL,
    Unit VARCHAR(20) NOT NULL,
    ReadingTime DATETIME2 NOT NULL DEFAULT SYSDATETIME()
)

-- ALERT TABLE
CREATE TABLE Alert (
    AlertId INT IDENTITY(1,1) PRIMARY KEY,
    DeviceId INT NOT NULL REFERENCES Device(DeviceId),
    ReadingId INT REFERENCES Reading(ReadingId),
    RuleId INT REFERENCES ThresholdRule(RuleId),
    AlertMessage VARCHAR(300) NOT NULL,
    Severity VARCHAR(20) NOT NULL,
    AlertStatus VARCHAR(20) NOT NULL DEFAULT 'Open',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
)

-- WORK ORDER TABLE
CREATE TABLE WorkOrder (
    WorkOrderId INT IDENTITY(1,1) PRIMARY KEY,
    DeviceId INT NOT NULL REFERENCES Device(DeviceId),
    TechnicianId INT REFERENCES Technician(TechnicianId),
    IssueDescription VARCHAR(300) NOT NULL,
    WorkOrderStatus VARCHAR(30) NOT NULL DEFAULT 'Open',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    ClosedAt DATETIME2,
    CONSTRAINT CK_WorkOrder_Status CHECK (WorkOrderStatus IN ('Open', 'Assigned', 'Closed')),
    CONSTRAINT CK_WorkOrder_ClosedDate CHECK (ClosedAt IS NULL OR ClosedAt >= CreatedAt)
)

-- 2. INSERT SAMPLE RECORDS

-- BUILDING RECORDS
INSERT INTO Building (BuildingName, Address, City)
VALUES
('Hexaware', ' Siruseri', 'Chennai'),
('Tidal Park', 'OMR Road', 'Chennai'),
('Tech Park', 'Electronic City', 'Bangalore'),
('Global Systems', 'MG Road', 'Bangalore'),
('Smart Towers', 'Hitech City', 'Hyderabad')

-- ZONE RECORDS
INSERT INTO Zone (BuildingId, ZoneName, FloorNumber)
VALUES
(1, 'Meeting Room', 1),
(2, 'Server Room', 2),
(3, 'Employee Workspace', 3),
(4, 'Conference Hall', 1),
(5, 'Data Center', 4)

-- TECHNICIAN RECORDS
INSERT INTO Technician (TechnicianName, Email, Phone, Specialization, TechnicianStatus)
VALUES
('Dharshini', 'dharshini@gmail.com', '9876543210', 'Temperature Sensors', 'Active'),
('Rocky', 'rocky@gmail.com', '9876543211', 'Power Meters', 'Active'),
('Laksh', 'laksh@gmail.com', '9876543212', 'IoT Devices', 'Active'),
('Jacky', 'jacky@gmail.com', '9876543213', 'Network Devices', 'Active'),
('Ajay', 'ajay@gmail.com', '9876543214', 'Electrical Systems', 'Active')

-- DEVICE RECORDS
INSERT INTO Device (ZoneId, DeviceName, DeviceType, SerialNumber, DeviceStatus, InstallationDate)
VALUES
(1, 'Temperature Sensor 01', 'Temperature', 'TEMP001', 'Online', '2026-01-10'),
(2, 'Power Meter 01', 'Power', 'POWER001', 'Online', '2026-01-12'),
(3, 'Temperature Sensor 02', 'Temperature', 'TEMP002', 'Offline', '2026-01-15'),
(4, 'Power Meter 02', 'Power', 'POWER002', 'Online', '2026-01-18'),
(5, 'Temperature Sensor 03', 'Temperature', 'TEMP003', 'Online', '2026-01-20')

-- THRESHOLD RULE RECORDS
INSERT INTO ThresholdRule (RuleName, MetricType, MinimumValue, MaximumValue, Unit, RuleStatus)
VALUES
('High Temperature', 'Temperature', 18, 28, 'Celsius', 'Active'),
('Low Temperature', 'Temperature', 15, 18, 'Celsius', 'Active'),
('High Power Consumption', 'Power', 0, 200, 'kWh', 'Active'),
('Critical Power Consumption', 'Power', 0, 300, 'kWh', 'Active'),
('Temperature Warning', 'Temperature', 20, 30, 'Celsius', 'Active')

-- DEVICE THRESHOLD RULE RECORDS
INSERT INTO DeviceThresholdRule (DeviceId, RuleId)
VALUES
(1, 1),
(1, 2),
(2, 3),
(2, 4),
(3, 1),
(3, 5),
(4, 3),
(4, 4),
(5, 1),
(5, 5)

-- READING RECORDS
INSERT INTO Reading (DeviceId, ReadingValue, Unit, ReadingTime)
VALUES
(1, 25, 'Celsius', '2026-11-20 09:00:00'),
(1, 29, 'Celsius', '2026-11-20 10:00:00'),
(1, 32, 'Celsius', '2026-11-20 11:00:00'),
(2, 150, 'kWh', '2026-11-20 09:00:00'),
(2, 180, 'kWh', '2026-11-20 10:00:00'),
(2, 250, 'kWh', '2026-11-20 11:00:00'),
(3, 27, 'Celsius', '2026-11-20 09:00:00'),
(3, 31, 'Celsius', '2026-11-20 10:00:00'),
(3, 35, 'Celsius', '2026-11-20 11:00:00'),
(4, 100, 'kWh', '2026-11-20 09:00:00'),
(4, 220, 'kWh', '2026-11-20 10:00:00'),
(4, 280, 'kWh', '2026-11-20 11:00:00'),
(5, 24, 'Celsius', '2026-11-20 09:00:00'),
(5, 29, 'Celsius', '2026-11-20 10:00:00'),
(5, 33, 'Celsius', '2026-11-20 11:00:00')

-- ALERT RECORDS
INSERT INTO Alert (DeviceId, ReadingId, RuleId, AlertMessage, Severity, AlertStatus)
VALUES
(1, 2, 1, 'Temperature exceeded maximum limit', 'Medium', 'Open'),
(1, 3, 1, 'Critical temperature detected', 'High', 'Open'),
(2, 6, 3, 'Power consumption exceeded maximum limit', 'High', 'Open'),
(3, 8, 1, 'Temperature exceeded maximum limit', 'Medium', 'Open'),
(4, 11, 3, 'High power consumption detected', 'High', 'Open')

-- WORK ORDER RECORDS
INSERT INTO WorkOrder (DeviceId, TechnicianId, IssueDescription, WorkOrderStatus, CreatedAt)
VALUES
(1, 1, 'Temperature sensor requires inspection', 'Open', '2026-11-21'),
(2, 2, 'Power meter showing abnormal readings', 'Assigned', '2026-11-21'),
(3, 3, 'Temperature sensor is offline', 'Open', '2026-11-22'),
(4, 5, 'Power meter requires maintenance', 'Closed', '2026-11-22'),
(5, 4, 'Temperature sensor calibration required', 'Assigned', '2026-11-23')

-- 3. VERIFY RECORD COUNTS

SELECT 'Building' AS TableName, COUNT(*) AS TotalRecords FROM Building
UNION ALL SELECT 'Zone', COUNT(*) FROM Zone
UNION ALL SELECT 'Technician', COUNT(*) FROM Technician
UNION ALL SELECT 'Device', COUNT(*) FROM Device
UNION ALL SELECT 'ThresholdRule', COUNT(*) FROM ThresholdRule
UNION ALL SELECT 'DeviceThresholdRule', COUNT(*) FROM DeviceThresholdRule
UNION ALL SELECT 'Reading', COUNT(*) FROM Reading
UNION ALL SELECT 'Alert', COUNT(*) FROM Alert
UNION ALL SELECT 'WorkOrder', COUNT(*) FROM WorkOrder

-- VERIFY ALL TABLE RECORDS
SELECT * FROM Building;
SELECT * FROM Zone;
SELECT * FROM Technician;
SELECT * FROM Device;
SELECT * FROM ThresholdRule;
SELECT * FROM DeviceThresholdRule;
SELECT * FROM Reading;
SELECT * FROM Alert;
SELECT * FROM WorkOrder;
GO

-- 4. ENERGY VIEW
CREATE OR ALTER VIEW vw_EnergyPerZone
AS
SELECT
    B.BuildingName,
    Z.ZoneName,
    CAST(R.ReadingTime AS DATE) AS ReadingDate,
    SUM(R.ReadingValue) AS TotalEnergy
FROM Building B
INNER JOIN Zone Z ON B.BuildingId = Z.BuildingId
INNER JOIN Device D ON Z.ZoneId = D.ZoneId
INNER JOIN Reading R ON D.DeviceId = R.DeviceId
WHERE D.DeviceType = 'Power'
  AND R.Unit = 'kWh'
GROUP BY B.BuildingName, Z.ZoneId, Z.ZoneName, CAST(R.ReadingTime AS DATE);
GO

-- VIEW CHECK
SELECT * FROM vw_EnergyPerZone;
SELECT * FROM INFORMATION_SCHEMA.VIEWS

-- 5. COMMIT TRANSACTION
BEGIN TRANSACTION;

UPDATE Device
SET DeviceStatus = 'Offline'
WHERE DeviceId = 1;

INSERT INTO WorkOrder (DeviceId, TechnicianId, IssueDescription, WorkOrderStatus)
VALUES (1, 1, 'Device maintenance required', 'Open');

COMMIT TRANSACTION
-- 6. ROLLBACK TRANSACTION

BEGIN TRANSACTION;
UPDATE Device
SET DeviceStatus = 'Online'
WHERE DeviceId = 1;

ROLLBACK TRANSACTION;

-- TRANSACTION CHECK
SELECT * FROM Device WHERE DeviceId = 1;
SELECT * FROM WorkOrder WHERE DeviceId = 1;

-- 7. REPORTS
-- ENERGY REPORT
SELECT
    B.BuildingName,
    Z.ZoneName,
    CAST(R.ReadingTime AS DATE) AS ReadingDate,
    SUM(R.ReadingValue) AS TotalEnergyUsed,
    R.Unit
FROM Reading R
INNER JOIN Device D ON R.DeviceId = D.DeviceId
INNER JOIN Zone Z ON D.ZoneId = Z.ZoneId
INNER JOIN Building B ON Z.BuildingId = B.BuildingId
WHERE R.Unit = 'kWh'
GROUP BY B.BuildingName, Z.ZoneName, CAST(R.ReadingTime AS DATE), R.Unit
ORDER BY ReadingDate, B.BuildingName, Z.ZoneName;

-- OFFLINE DEVICES REPORT: refresh the 30-minute inactivity state before listing.
UPDATE Device
SET DeviceStatus = 'Offline'
WHERE ISNULL(DeviceStatus, '') <> 'Offline'
  AND NOT EXISTS
  (
      SELECT 1 FROM Reading R
      WHERE R.DeviceId = Device.DeviceId
        AND R.ReadingTime >= DATEADD(MINUTE, -30, SYSDATETIME())
        AND R.ReadingTime <= SYSDATETIME()
  );

SELECT
    D.DeviceId,
    D.DeviceName,
    D.DeviceType,
    D.SerialNumber,
    D.DeviceStatus,
    Z.ZoneName,
    B.BuildingName
FROM Device D
INNER JOIN Zone Z ON D.ZoneId = Z.ZoneId
INNER JOIN Building B ON Z.BuildingId = B.BuildingId
WHERE D.DeviceStatus = 'Offline'
ORDER BY D.DeviceId;

-- WORK ORDER REPORT
SELECT
    W.WorkOrderStatus,
    COUNT(W.WorkOrderId) AS TotalWorkOrders
FROM WorkOrder W
GROUP BY W.WorkOrderStatus
ORDER BY W.WorkOrderStatus;

-- 8. DATABASE STRUCTURE VALIDATION
-- TABLE VALIDATION
SELECT TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;

-- PRIMARY KEY CHECK
SELECT
    TABLE_NAME,
    COLUMN_NAME,
    CONSTRAINT_NAME
FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
WHERE TABLE_NAME IN ('Building','Zone','Technician','Device','ThresholdRule','DeviceThresholdRule','Reading','Alert','WorkOrder')
AND CONSTRAINT_NAME IN (
    SELECT CONSTRAINT_NAME
    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_TYPE = 'PRIMARY KEY'
)
ORDER BY TABLE_NAME;

-- FOREIGN KEY CHECK
SELECT
    OBJECT_NAME(FK.parent_object_id) AS TableName,
    COL_NAME(FKC.parent_object_id, FKC.parent_column_id) AS ForeignKeyColumn,
    OBJECT_NAME(FK.referenced_object_id) AS ReferencedTable,
    COL_NAME(FKC.referenced_object_id, FKC.referenced_column_id) AS ReferencedColumn
FROM sys.foreign_keys FK
INNER JOIN sys.foreign_key_columns FKC
ON FK.object_id = FKC.constraint_object_id
ORDER BY TableName;


-- UNIQUE CONSTRAINT CHECK
SELECT
    TABLE_NAME,
    CONSTRAINT_NAME,
    COLUMN_NAME
FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
WHERE CONSTRAINT_NAME IN (
    SELECT CONSTRAINT_NAME
    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_TYPE = 'UNIQUE'
)
ORDER BY TABLE_NAME;


-- COLUMN STRUCTURE VALIDATION
SELECT
    TABLE_NAME,
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME IN ('Building','Zone','Technician','Device','ThresholdRule','DeviceThresholdRule','Reading','Alert','WorkOrder')
ORDER BY TABLE_NAME, ORDINAL_POSITION;



-- 9. CHECK EXISTING DATA BEFORE ADDING CONSTRAINTS

-- THRESHOLD VALIDATION
SELECT *
FROM ThresholdRule
WHERE MinimumValue > MaximumValue;

-- FLOOR VALIDATION
SELECT *
FROM Zone
WHERE FloorNumber < 0;

-- WORK ORDER DATE VALIDATION
SELECT *
FROM WorkOrder
WHERE ClosedAt < CreatedAt;


-- 10. CHECK CONSTRAINTS
-- Threshold, floor, device-type/status and work-order checks are declared in CREATE TABLE above.
-- VERIFY CHECK CONSTRAINTS
SELECT
    T.TABLE_NAME,
    C.CONSTRAINT_NAME,
    C.CHECK_CLAUSE
FROM INFORMATION_SCHEMA.CHECK_CONSTRAINTS C
INNER JOIN INFORMATION_SCHEMA.CONSTRAINT_TABLE_USAGE T
ON C.CONSTRAINT_NAME = T.CONSTRAINT_NAME
ORDER BY T.TABLE_NAME;


-- 11. INDEX VALIDATION

SELECT
    T.name AS TableName,
    I.name AS IndexName,
    I.type_desc AS IndexType,
    I.is_primary_key AS IsPrimaryKey,
    I.is_unique AS IsUnique
FROM sys.indexes I
INNER JOIN sys.tables T ON I.object_id = T.object_id
WHERE T.is_ms_shipped = 0
ORDER BY T.name, I.name;

-- 12. CREATE PERFORMANCE INDEXES
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

-- DEVICE INDEX
CREATE NONCLUSTERED INDEX IX_Device_ZoneId
ON Device (ZoneId)

-- READING INDEX
GO
CREATE NONCLUSTERED INDEX IX_Reading_DeviceId_ReadingTime
ON Reading (DeviceId, ReadingTime);

-- ALERT INDEX
CREATE NONCLUSTERED INDEX IX_Alert_DeviceId
ON Alert (DeviceId);

-- WORK ORDER STATUS INDEX
CREATE NONCLUSTERED INDEX IX_WorkOrder_Status
ON WorkOrder (WorkOrderStatus);

-- WORK ORDER TECHNICIAN AVAILABILITY: one Assigned order per technician
CREATE UNIQUE NONCLUSTERED INDEX UX_WorkOrder_AssignedTechnician
ON WorkOrder (TechnicianId)
WHERE WorkOrderStatus = 'Assigned';

-- LOCKED ALERT-SUPPRESSION WINDOW LOOKUP
CREATE NONCLUSTERED INDEX IX_Alert_DeviceRuleCreatedAt
ON Alert (DeviceId, RuleId, CreatedAt);

-- 13. JOIN OPERATIONS

-- BUILDING AND DEVICE RELATIONSHIP
SELECT
    B.BuildingId,
    B.BuildingName,
    Z.ZoneId,
    Z.ZoneName,
    D.*
FROM Building B
INNER JOIN Zone Z ON B.BuildingId = Z.BuildingId
INNER JOIN Device D ON Z.ZoneId = D.ZoneId;


-- DEVICE AND READING RELATIONSHIP
SELECT
    D.DeviceId,
    D.DeviceName,
    R.*
FROM Device D
INNER JOIN Reading R ON D.DeviceId = R.DeviceId
ORDER BY D.DeviceId;

-- DEVICE AND ALERT RELATIONSHIP
SELECT
    D.DeviceId,
    D.DeviceName,
    A.*
FROM Device D
INNER JOIN Alert A ON D.DeviceId = A.DeviceId;

-- WORK ORDER RELATIONSHIP
SELECT
    W.WorkOrderId,
    W.IssueDescription,
    W.WorkOrderStatus,
    D.DeviceName,
    T.TechnicianName
FROM WorkOrder W
INNER JOIN Device D ON W.DeviceId = D.DeviceId
INNER JOIN Technician T ON W.TechnicianId = T.TechnicianId;

-- DEVICE AND THRESHOLD RELATIONSHIP
SELECT
    D.DeviceId,
    D.DeviceName,
    TR.RuleName,
    TR.MetricType,
    TR.MinimumValue,
    TR.MaximumValue
FROM Device D
INNER JOIN DeviceThresholdRule DTR ON D.DeviceId = DTR.DeviceId
INNER JOIN ThresholdRule TR ON DTR.RuleId = TR.RuleId;

-- 14. CRUD OPERATIONS

-- INSERT TEMPORARY BUILDING
INSERT INTO Building (BuildingName, Address)
VALUES ('CRUD_Delete_Test', 'Test Address');

-- VERIFY TEMPORARY BUILDING
SELECT *
FROM Building
WHERE BuildingName = 'CRUD_Delete_Test';

-- DELETE TEMPORARY BUILDING
DELETE FROM Building
WHERE BuildingName = 'CRUD_Delete_Test';

-- VERIFY DELETE (EXPECTED: ZERO ROWS)
SELECT *
FROM Building
WHERE BuildingName = 'CRUD_Delete_Test';

-- 15. DATABASE TESTING

-- DEVICE ZONE VALIDATION
SELECT D.*
FROM Device D
LEFT JOIN Zone Z ON D.ZoneId = Z.ZoneId
WHERE Z.ZoneId IS NULL;


-- READING DEVICE VALIDATION
SELECT R.*
FROM Reading R
LEFT JOIN Device D ON R.DeviceId = D.DeviceId
WHERE D.DeviceId IS NULL;


-- ALERT DEVICE VALIDATION
SELECT A.*
FROM Alert A
LEFT JOIN Device D ON A.DeviceId = D.DeviceId
WHERE D.DeviceId IS NULL;


-- WORK ORDER DEVICE VALIDATION
SELECT W.*
FROM WorkOrder W
LEFT JOIN Device D ON W.DeviceId = D.DeviceId
WHERE D.DeviceId IS NULL;


-- WORK ORDER TECHNICIAN VALIDATION
SELECT W.*
FROM WorkOrder W
LEFT JOIN Technician T ON W.TechnicianId = T.TechnicianId
WHERE W.TechnicianId IS NOT NULL
AND T.TechnicianId IS NULL;

-- 16. FINAL VERIFICATION

-- CURRENT DATABASE
SELECT DB_NAME() AS CurrentDatabase;

-- VERIFY ALL NINE TABLES
SELECT TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;

-- VERIFY RECORD COUNTS
SELECT 'Building' AS TableName, COUNT(*) AS Total FROM Building
UNION ALL SELECT 'Zone', COUNT(*) FROM Zone
UNION ALL SELECT 'Technician', COUNT(*) FROM Technician
UNION ALL SELECT 'Device', COUNT(*) FROM Device
UNION ALL SELECT 'ThresholdRule', COUNT(*) FROM ThresholdRule
UNION ALL SELECT 'DeviceThresholdRule', COUNT(*) FROM DeviceThresholdRule
UNION ALL SELECT 'Reading', COUNT(*) FROM Reading
UNION ALL SELECT 'Alert', COUNT(*) FROM Alert
UNION ALL SELECT 'WorkOrder', COUNT(*) FROM WorkOrder;

--Check server name for the db connection
SELECT @@SERVERNAME AS ServerName;



USE IoTSmartBuildingDB;

SELECT
    TABLE_NAME,
    COLUMN_NAME,
    DATA_TYPE,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
ORDER BY TABLE_NAME, ORDINAL_POSITION;