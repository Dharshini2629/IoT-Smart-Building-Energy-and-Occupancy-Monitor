USE IoTSmartBuildingDB;
GO

CREATE OR ALTER VIEW dbo.vw_EnergyPerZone
AS
	SELECT
		B.BuildingName,
		Z.ZoneId,
		Z.ZoneName,
		CAST(R.ReadingTime AS DATE) AS ReadingDate,
		SUM(R.ReadingValue) AS TotalEnergy
	FROM dbo.Building AS B
	INNER JOIN dbo.Zone AS Z ON Z.BuildingId = B.BuildingId
	INNER JOIN dbo.Device AS D ON D.ZoneId = Z.ZoneId
	INNER JOIN dbo.Reading AS R ON R.DeviceId = D.DeviceId
	WHERE D.DeviceType = 'Power'
	  AND R.Unit = 'kWh'
	GROUP BY B.BuildingName, Z.ZoneId, Z.ZoneName, CAST(R.ReadingTime AS DATE);
GO
