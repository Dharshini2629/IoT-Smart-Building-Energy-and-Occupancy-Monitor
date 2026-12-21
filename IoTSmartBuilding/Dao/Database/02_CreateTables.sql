USE IoTSmartBuildingDB;
GO

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

CREATE TABLE dbo.Building (
	BuildingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Building PRIMARY KEY,
	BuildingName VARCHAR(100) NOT NULL,
	Address VARCHAR(200) NOT NULL,
	City VARCHAR(50) NULL,
	CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Building_CreatedAt DEFAULT SYSDATETIME(),
	CONSTRAINT UQ_Building_Name_Address UNIQUE (BuildingName, Address)
);

CREATE TABLE dbo.Zone (
	ZoneId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Zone PRIMARY KEY,
	BuildingId INT NOT NULL,
	ZoneName VARCHAR(100) NOT NULL,
	FloorNumber INT NULL,
	CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Zone_CreatedAt DEFAULT SYSDATETIME(),
	CONSTRAINT FK_Zone_Building FOREIGN KEY (BuildingId) REFERENCES dbo.Building(BuildingId),
	CONSTRAINT UQ_Zone_Building_Name UNIQUE (BuildingId, ZoneName),
	CONSTRAINT CK_Zone_FloorNumber CHECK (FloorNumber IS NULL OR FloorNumber >= 0)
);

CREATE TABLE dbo.Technician (
	TechnicianId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Technician PRIMARY KEY,
	TechnicianName VARCHAR(100) NOT NULL,
	Email VARCHAR(100) NOT NULL CONSTRAINT UQ_Technician_Email UNIQUE,
	Phone VARCHAR(15) NULL,
	Specialization VARCHAR(100) NULL,
	TechnicianStatus VARCHAR(20) NOT NULL CONSTRAINT DF_Technician_Status DEFAULT 'Active'
);

CREATE TABLE dbo.Device (
	DeviceId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Device PRIMARY KEY,
	ZoneId INT NOT NULL,
	DeviceName VARCHAR(100) NOT NULL,
	DeviceType VARCHAR(50) NOT NULL,
	SerialNumber VARCHAR(100) NOT NULL CONSTRAINT UQ_Device_SerialNumber UNIQUE,
	DeviceStatus VARCHAR(20) NOT NULL CONSTRAINT DF_Device_Status DEFAULT 'Online',
	InstallationDate DATE NULL,
	CONSTRAINT FK_Device_Zone FOREIGN KEY (ZoneId) REFERENCES dbo.Zone(ZoneId),
	CONSTRAINT CK_Device_Type CHECK (DeviceType IN ('Power', 'Temperature'))
);

CREATE TABLE dbo.ThresholdRule (
	RuleId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ThresholdRule PRIMARY KEY,
	RuleName VARCHAR(100) NOT NULL,
	MetricType VARCHAR(50) NOT NULL,
	MinimumValue DECIMAL(10,2) NULL,
	MaximumValue DECIMAL(10,2) NULL,
	Unit VARCHAR(20) NOT NULL,
	RuleStatus VARCHAR(20) NOT NULL CONSTRAINT DF_ThresholdRule_Status DEFAULT 'Active',
	CONSTRAINT CK_ThresholdRule_MinMax CHECK (MinimumValue IS NULL OR MaximumValue IS NULL OR MinimumValue <= MaximumValue)
);

CREATE TABLE dbo.DeviceThresholdRule (
	DeviceId INT NOT NULL,
	RuleId INT NOT NULL,
	AssignedAt DATETIME2 NOT NULL CONSTRAINT DF_DeviceThresholdRule_AssignedAt DEFAULT SYSDATETIME(),
	CONSTRAINT PK_DeviceThresholdRule PRIMARY KEY (DeviceId, RuleId),
	CONSTRAINT FK_DeviceThresholdRule_Device FOREIGN KEY (DeviceId) REFERENCES dbo.Device(DeviceId),
	CONSTRAINT FK_DeviceThresholdRule_Rule FOREIGN KEY (RuleId) REFERENCES dbo.ThresholdRule(RuleId)
);

CREATE TABLE dbo.Reading (
	ReadingId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reading PRIMARY KEY,
	DeviceId INT NOT NULL,
	ReadingValue DECIMAL(12,2) NOT NULL,
	Unit VARCHAR(20) NOT NULL,
	ReadingTime DATETIME2 NOT NULL CONSTRAINT DF_Reading_ReadingTime DEFAULT SYSDATETIME(),
	CONSTRAINT FK_Reading_Device FOREIGN KEY (DeviceId) REFERENCES dbo.Device(DeviceId)
);

CREATE TABLE dbo.Alert (
	AlertId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Alert PRIMARY KEY,
	DeviceId INT NOT NULL,
	ReadingId INT NULL,
	RuleId INT NULL,
	AlertMessage VARCHAR(300) NOT NULL,
	Severity VARCHAR(20) NOT NULL,
	AlertStatus VARCHAR(20) NOT NULL CONSTRAINT DF_Alert_Status DEFAULT 'Open',
	CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Alert_CreatedAt DEFAULT SYSDATETIME(),
	CONSTRAINT FK_Alert_Device FOREIGN KEY (DeviceId) REFERENCES dbo.Device(DeviceId),
	CONSTRAINT FK_Alert_Reading FOREIGN KEY (ReadingId) REFERENCES dbo.Reading(ReadingId),
	CONSTRAINT FK_Alert_Rule FOREIGN KEY (RuleId) REFERENCES dbo.ThresholdRule(RuleId)
);
CREATE INDEX IX_Alert_DeviceRuleCreatedAt ON dbo.Alert (DeviceId, RuleId, CreatedAt);
CREATE INDEX IX_Reading_DeviceReadingTime ON dbo.Reading (DeviceId, ReadingTime);

CREATE TABLE dbo.WorkOrder (
	WorkOrderId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_WorkOrder PRIMARY KEY,
	DeviceId INT NOT NULL,
	TechnicianId INT NULL,
	IssueDescription VARCHAR(300) NOT NULL,
	WorkOrderStatus VARCHAR(30) NOT NULL CONSTRAINT DF_WorkOrder_Status DEFAULT 'Open',
	CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_WorkOrder_CreatedAt DEFAULT SYSDATETIME(),
	ClosedAt DATETIME2 NULL,
	CONSTRAINT FK_WorkOrder_Device FOREIGN KEY (DeviceId) REFERENCES dbo.Device(DeviceId),
	CONSTRAINT FK_WorkOrder_Technician FOREIGN KEY (TechnicianId) REFERENCES dbo.Technician(TechnicianId),
	CONSTRAINT CK_WorkOrder_Status CHECK (WorkOrderStatus IN ('Open', 'Assigned', 'Closed')),
	CONSTRAINT CK_WorkOrder_ClosedDate CHECK (ClosedAt IS NULL OR ClosedAt >= CreatedAt)
);
CREATE UNIQUE INDEX UX_WorkOrder_AssignedTechnician
	ON dbo.WorkOrder (TechnicianId)
	WHERE WorkOrderStatus = 'Assigned';
GO
