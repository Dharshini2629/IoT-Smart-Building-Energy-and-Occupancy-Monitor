USE IoTSmartBuildingDB;
GO

INSERT INTO dbo.Building (BuildingName, Address, City) VALUES
('Hexaware', 'Siruseri', 'Chennai'),
('Tidal Park', 'OMR Road', 'Chennai'),
('Tech Park', 'Electronic City', 'Bangalore'),
('Global Systems', 'MG Road', 'Bangalore'),
('Smart Towers', 'Hitech City', 'Hyderabad');

INSERT INTO dbo.Zone (BuildingId, ZoneName, FloorNumber) VALUES
(1, 'Meeting Room', 1),
(2, 'Server Room', 2),
(3, 'Employee Workspace', 3),
(4, 'Conference Hall', 1),
(5, 'Data Center', 4);

INSERT INTO dbo.Technician (TechnicianName, Email, Phone, Specialization, TechnicianStatus) VALUES
('Dharshini', 'dharshini@example.test', '9876543210', 'Temperature Sensors', 'Active'),
('Rocky', 'rocky@example.test', '9876543211', 'Power Meters', 'Active'),
('Laksh', 'laksh@example.test', '9876543212', 'IoT Devices', 'Active'),
('Jacky', 'jacky@example.test', '9876543213', 'Network Devices', 'Active'),
('Ajay', 'ajay@example.test', '9876543214', 'Electrical Systems', 'Active');

INSERT INTO dbo.Device (ZoneId, DeviceName, DeviceType, SerialNumber, DeviceStatus, InstallationDate) VALUES
(1, 'Temperature Sensor 01', 'Temperature', 'TEMP001', 'Online', '2026-01-10'),
(2, 'Power Meter 01', 'Power', 'POWER001', 'Online', '2026-01-12'),
(3, 'Temperature Sensor 02', 'Temperature', 'TEMP002', 'Offline', '2026-01-15'),
(4, 'Power Meter 02', 'Power', 'POWER002', 'Online', '2026-01-18'),
(5, 'Temperature Sensor 03', 'Temperature', 'TEMP003', 'Online', '2026-01-20');

INSERT INTO dbo.ThresholdRule (RuleName, MetricType, MinimumValue, MaximumValue, Unit, RuleStatus) VALUES
('High Temperature', 'Temperature', 18, 28, 'Celsius', 'Active'),
('Low Temperature', 'Temperature', 15, 18, 'Celsius', 'Active'),
('High Power Consumption', 'Power', 0, 200, 'kWh', 'Active'),
('Critical Power Consumption', 'Power', 0, 300, 'kWh', 'Active'),
('Temperature Warning', 'Temperature', 20, 30, 'Celsius', 'Active');

INSERT INTO dbo.DeviceThresholdRule (DeviceId, RuleId) VALUES
(1, 1), (1, 2), (2, 3), (2, 4), (3, 1),
(3, 5), (4, 3), (4, 4), (5, 1), (5, 5);

INSERT INTO dbo.Reading (DeviceId, ReadingValue, Unit, ReadingTime) VALUES
(1, 25, 'Celsius', '2026-11-20T09:00:00'),
(1, 29, 'Celsius', '2026-11-20T10:00:00'),
(1, 32, 'Celsius', '2026-11-20T11:00:00'),
(2, 150, 'kWh', '2026-11-20T09:00:00'),
(2, 180, 'kWh', '2026-11-20T10:00:00'),
(2, 250, 'kWh', '2026-11-20T11:00:00'),
(3, 27, 'Celsius', '2026-11-20T09:00:00'),
(3, 31, 'Celsius', '2026-11-20T10:00:00'),
(3, 35, 'Celsius', '2026-11-20T11:00:00'),
(4, 100, 'kWh', '2026-11-20T09:00:00'),
(4, 220, 'kWh', '2026-11-20T10:00:00'),
(4, 280, 'kWh', '2026-11-20T11:00:00'),
(5, 24, 'Celsius', '2026-11-20T09:00:00'),
(5, 29, 'Celsius', '2026-11-20T10:00:00'),
(5, 33, 'Celsius', '2026-11-20T11:00:00');

INSERT INTO dbo.Alert (DeviceId, ReadingId, RuleId, AlertMessage, Severity, AlertStatus) VALUES
(1, 2, 1, 'Temperature exceeded maximum limit', 'Medium', 'Open'),
(1, 3, 1, 'Critical temperature detected', 'High', 'Open'),
(2, 6, 3, 'Power consumption exceeded maximum limit', 'High', 'Open'),
(3, 8, 1, 'Temperature exceeded maximum limit', 'Medium', 'Open'),
(4, 11, 3, 'High power consumption detected', 'High', 'Open');

INSERT INTO dbo.WorkOrder (DeviceId, TechnicianId, IssueDescription, WorkOrderStatus, CreatedAt, ClosedAt) VALUES
(1, 1, 'Temperature sensor requires inspection', 'Open', '2026-11-21T00:00:00', NULL),
(2, 2, 'Power meter showing abnormal readings', 'Assigned', '2026-11-21T00:00:00', NULL),
(3, 3, 'Temperature sensor is offline', 'Open', '2026-11-22T00:00:00', NULL),
(4, 5, 'Power meter requires maintenance', 'Closed', '2026-11-22T00:00:00', '2026-11-22T12:00:00'),
(5, 4, 'Temperature sensor calibration required', 'Assigned', '2026-11-23T00:00:00', NULL);
GO
