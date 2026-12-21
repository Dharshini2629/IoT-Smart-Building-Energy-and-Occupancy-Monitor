USE IoTSmartBuildingDB;
GO

-- Commit example: update a device and create its work order atomically.
BEGIN TRY
	BEGIN TRANSACTION;

	DECLARE @DeviceId INT = (SELECT MIN(DeviceId) FROM dbo.Device);

	IF @DeviceId IS NULL
		THROW 50001, 'Insert sample devices before running this transaction.', 1;

	UPDATE dbo.Device
	SET DeviceStatus = 'Offline'
	WHERE DeviceId = @DeviceId;

	INSERT INTO dbo.WorkOrder (DeviceId, TechnicianId, IssueDescription, WorkOrderStatus)
	VALUES (@DeviceId, NULL, 'Transaction demonstration work order', 'Open');

	COMMIT TRANSACTION;
END TRY
BEGIN CATCH
	IF XACT_STATE() <> 0
		ROLLBACK TRANSACTION;
	THROW;
END CATCH;
GO

-- Rollback example: this change is deliberately undone.
BEGIN TRANSACTION;
UPDATE dbo.Device
SET DeviceStatus = 'Online'
WHERE DeviceId = (SELECT MIN(DeviceId) FROM dbo.Device);
ROLLBACK TRANSACTION;
GO
