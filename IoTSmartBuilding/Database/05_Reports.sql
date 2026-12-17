USE IoTSmartBuildingDB;
GO

-- R1: Energy used per zone per day. Set the report date as needed.
DECLARE @ReportDate DATE = '2026-11-20';
SELECT BuildingName, ZoneId, ZoneName, ReadingDate, TotalEnergy AS EnergyKWh
FROM dbo.vw_EnergyPerZone
WHERE ReadingDate = @ReportDate
ORDER BY BuildingName, ZoneName;

-- R2: Devices currently marked offline.
SELECT D.DeviceId, D.DeviceName, D.DeviceType, D.SerialNumber,
	   D.DeviceStatus, Z.ZoneName, B.BuildingName
FROM dbo.Device AS D
INNER JOIN dbo.Zone AS Z ON Z.ZoneId = D.ZoneId
INNER JOIN dbo.Building AS B ON B.BuildingId = Z.BuildingId
WHERE D.DeviceStatus = 'Offline'
ORDER BY B.BuildingName, Z.ZoneName, D.DeviceName;

-- R3: Work-order totals grouped by lifecycle status.
SELECT WorkOrderStatus AS Status, COUNT(*) AS TotalCount
FROM dbo.WorkOrder
GROUP BY WorkOrderStatus
ORDER BY WorkOrderStatus;
GO
