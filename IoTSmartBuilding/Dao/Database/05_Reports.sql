USE IoTSmartBuildingDB;
GO

-- R1: Energy used per zone per day. Set the report date as needed.
DECLARE @ReportDate DATE = '2026-11-20';
SELECT BuildingName, ZoneId, ZoneName, ReadingDate, TotalEnergy AS EnergyKWh
FROM dbo.vw_EnergyPerZone
WHERE ReadingDate = @ReportDate
ORDER BY BuildingName, ZoneName;

-- R2: Refresh BR2 status, then report devices that are currently offline.
UPDATE dbo.Device
SET DeviceStatus = 'Offline'
WHERE ISNULL(DeviceStatus, '') <> 'Offline'
  AND NOT EXISTS
  (
	  SELECT 1
	  FROM dbo.Reading AS R
	  WHERE R.DeviceId = dbo.Device.DeviceId
		AND R.ReadingTime >= DATEADD(MINUTE, -30, SYSDATETIME())
		AND R.ReadingTime <= SYSDATETIME()
  );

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

-- Optional work-order detail view used by the console's status filter.
DECLARE @WorkOrderStatus VARCHAR(30) = 'Assigned';
SELECT W.WorkOrderId, W.DeviceId, W.WorkOrderStatus, W.IssueDescription,
       T.TechnicianName
FROM dbo.WorkOrder AS W
LEFT JOIN dbo.Technician AS T ON T.TechnicianId = W.TechnicianId
WHERE W.WorkOrderStatus = @WorkOrderStatus
ORDER BY W.CreatedAt DESC;
GO
