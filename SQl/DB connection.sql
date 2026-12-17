
USE IoTSmartBuildingDB;
GO

-- 1. Column details, identity columns and defaults
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS DataType,
    c.max_length AS MaxLength,
    c.precision,
    c.scale,
    c.is_nullable AS IsNullable,
    c.is_identity AS IsIdentity,
    dc.definition AS DefaultValue
FROM sys.tables t
JOIN sys.columns c
    ON t.object_id = c.object_id
JOIN sys.types ty
    ON c.user_type_id = ty.user_type_id
LEFT JOIN sys.default_constraints dc
    ON c.default_object_id = dc.object_id
ORDER BY t.name, c.column_id;

-- 2. Primary keys
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    ic.key_ordinal AS KeyOrder
FROM sys.indexes i
JOIN sys.index_columns ic
    ON i.object_id = ic.object_id
    AND i.index_id = ic.index_id
JOIN sys.columns c
    ON ic.object_id = c.object_id
    AND ic.column_id = c.column_id
JOIN sys.tables t
    ON i.object_id = t.object_id
WHERE i.is_primary_key = 1
ORDER BY t.name, ic.key_ordinal;

-- 3. Foreign keys
SELECT
    OBJECT_NAME(fkc.parent_object_id) AS TableName,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnName,
    OBJECT_NAME(fkc.referenced_object_id) AS ReferencedTable,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id)
        AS ReferencedColumn
FROM sys.foreign_key_columns fkc
ORDER BY TableName;
GO

-- Check device types and statuses
SELECT DISTINCT DeviceType, DeviceStatus
FROM Device;

-- Check existing reading units and values
SELECT DISTINCT Unit
FROM Reading;

-- Check available technician statuses
SELECT DISTINCT TechnicianStatus
FROM Technician;

-- Check work order statuses
SELECT DISTINCT WorkOrderStatus
FROM WorkOrder;

-- Check existing threshold metrics
SELECT DISTINCT MetricType, Unit
FROM ThresholdRule;
GO
