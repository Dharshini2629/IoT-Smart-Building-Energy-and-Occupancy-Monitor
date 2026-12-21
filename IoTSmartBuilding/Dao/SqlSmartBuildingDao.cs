using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;
using IoTSmartBuilding.Util;

namespace IoTSmartBuilding.Dao
{
    public class SqlSmartBuildingDao : ISmartBuildingDao, IDisposable
    {
        private readonly SqlConnection _connection = DbConnection.GetConnection();
        private bool _disposed;

        private void OpenConnection()
        {
            if (_connection.State != ConnectionState.Open)
                _connection.Open();
        }

        private void CloseConnection()
        {
            if (_connection.State != ConnectionState.Closed)
                _connection.Close();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            CloseConnection();
            _connection.Dispose();
            _disposed = true;
        }

        public List<Building> GetBuildings()
        {
            List<Building> buildings = new List<Building>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT BuildingId, BuildingName, Address, City, CreatedAt
                    FROM dbo.Building
                    ORDER BY BuildingName, BuildingId;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    buildings.Add(new Building(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetDateTime(4)));
                }
                return buildings;
            }
            finally { CloseConnection(); }
        }

        public List<Zone> GetZones()
        {
            List<Zone> zones = new List<Zone>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT z.ZoneId, z.BuildingId, z.ZoneName, z.FloorNumber, z.CreatedAt, b.BuildingName
                    FROM dbo.Zone AS z
                    INNER JOIN dbo.Building AS b ON b.BuildingId = z.BuildingId
                    ORDER BY b.BuildingName, z.ZoneName, z.ZoneId;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    Zone zone = new Zone(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetInt32(3), reader.GetDateTime(4));
                    zone.BuildingName = reader.GetString(5);
                    zones.Add(zone);
                }
                return zones;
            }
            finally { CloseConnection(); }
        }

        public List<Device> GetDevices()
        {
            List<Device> devices = new List<Device>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT d.DeviceId, d.ZoneId, d.DeviceName, d.DeviceType, d.SerialNumber,
                           d.DeviceStatus, d.InstallationDate, z.ZoneName, b.BuildingName
                    FROM dbo.Device AS d
                    INNER JOIN dbo.Zone AS z ON z.ZoneId = d.ZoneId
                    INNER JOIN dbo.Building AS b ON b.BuildingId = z.BuildingId
                    ORDER BY d.DeviceName, d.DeviceId;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    Device device = new Device(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                        reader.GetString(3), reader.GetString(4), reader.GetString(5),
                        reader.IsDBNull(6) ? null : reader.GetDateTime(6));
                    device.ZoneName = reader.GetString(7);
                    device.BuildingName = reader.GetString(8);
                    devices.Add(device);
                }
                return devices;
            }
            finally { CloseConnection(); }
        }

        public List<Technician> GetTechnicians()
        {
            List<Technician> technicians = new List<Technician>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT TechnicianId, TechnicianName, Email, Phone, Specialization, TechnicianStatus
                    FROM dbo.Technician
                    ORDER BY TechnicianName, TechnicianId;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    technicians.Add(new Technician(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetString(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetString(5)));
                }
                return technicians;
            }
            finally { CloseConnection(); }
        }

        public List<Technician> GetAvailableTechnicians()
        {
            List<Technician> technicians = new List<Technician>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT t.TechnicianId, t.TechnicianName, t.Email, t.Phone, t.Specialization, t.TechnicianStatus
                    FROM dbo.Technician AS t
                    WHERE t.TechnicianStatus = 'Active'
                      AND NOT EXISTS
                      (
                          SELECT 1 FROM dbo.WorkOrder AS w
                          WHERE w.TechnicianId = t.TechnicianId AND w.WorkOrderStatus = 'Assigned'
                      )
                    ORDER BY t.TechnicianName, t.TechnicianId;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    technicians.Add(new Technician(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetString(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetString(5)));
                }
                return technicians;
            }
            finally { CloseConnection(); }
        }

        public List<ThresholdRule> GetThresholdRules()
        {
            List<ThresholdRule> rules = new List<ThresholdRule>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT RuleId, RuleName, MetricType, MinimumValue, MaximumValue, Unit, RuleStatus
                    FROM dbo.ThresholdRule
                    ORDER BY RuleName, RuleId;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    rules.Add(new ThresholdRule(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                        reader.IsDBNull(4) ? null : reader.GetDecimal(4), reader.GetString(5), reader.GetString(6)));
                }
                return rules;
            }
            finally { CloseConnection(); }
        }

        public List<ThresholdRule> GetAvailableThresholdRules(int deviceId)
        {
            List<ThresholdRule> rules = new List<ThresholdRule>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT r.RuleId, r.RuleName, r.MetricType, r.MinimumValue, r.MaximumValue, r.Unit, r.RuleStatus
                    FROM dbo.ThresholdRule AS r
                    WHERE r.RuleStatus = 'Active'
                      AND r.MetricType = (SELECT d.DeviceType FROM dbo.Device AS d WHERE d.DeviceId = @DeviceId)
                      AND NOT EXISTS
                      (
                          SELECT 1 FROM dbo.DeviceThresholdRule AS dtr
                          WHERE dtr.DeviceId = @DeviceId AND dtr.RuleId = r.RuleId
                      )
                    ORDER BY r.RuleName, r.RuleId;", _connection);
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = deviceId;
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    rules.Add(new ThresholdRule(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                        reader.IsDBNull(4) ? null : reader.GetDecimal(4), reader.GetString(5), reader.GetString(6)));
                }
                return rules;
            }
            finally { CloseConnection(); }
        }

        public List<Reading> GetReadings()
        {
            List<Reading> readings = new List<Reading>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT r.ReadingId, r.DeviceId, r.ReadingValue, r.Unit, r.ReadingTime, d.DeviceName
                    FROM dbo.Reading AS r
                    INNER JOIN dbo.Device AS d ON d.DeviceId = r.DeviceId
                    ORDER BY r.ReadingTime DESC, r.ReadingId DESC;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    Reading reading = new Reading(reader.GetInt32(0), reader.GetInt32(1), reader.GetDecimal(2),
                        reader.GetString(3), reader.GetDateTime(4));
                    reading.DeviceName = reader.GetString(5);
                    readings.Add(reading);
                }
                return readings;
            }
            finally { CloseConnection(); }
        }

        public List<WorkOrder> GetAllWorkOrders()
        {
            List<WorkOrder> workOrders = new List<WorkOrder>();
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT w.WorkOrderId, w.DeviceId, w.TechnicianId, w.IssueDescription,
                           w.WorkOrderStatus, w.CreatedAt, w.ClosedAt, t.TechnicianName, d.DeviceName
                    FROM dbo.WorkOrder AS w
                    INNER JOIN dbo.Device AS d ON d.DeviceId = w.DeviceId
                    LEFT JOIN dbo.Technician AS t ON t.TechnicianId = w.TechnicianId
                    ORDER BY w.CreatedAt DESC, w.WorkOrderId DESC;", _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    WorkOrder workOrder = new WorkOrder(reader.GetInt32(0), reader.GetInt32(1),
                        reader.IsDBNull(2) ? null : reader.GetInt32(2), reader.GetString(3), reader.GetString(4),
                        reader.GetDateTime(5), reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                        reader.IsDBNull(7) ? null : reader.GetString(7));
                    workOrder.DeviceName = reader.GetString(8);
                    workOrders.Add(workOrder);
                }
                return workOrders;
            }
            finally { CloseConnection(); }
        }

        public int GetPowerReadingCount(int zoneId, DateTime startDate, DateTime endDate)
        {
            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(@"
                    SELECT COUNT(1)
                    FROM dbo.Reading AS r
                    INNER JOIN dbo.Device AS d ON d.DeviceId = r.DeviceId
                    WHERE d.ZoneId = @ZoneId AND d.DeviceType = 'Power' AND r.Unit = 'kWh'
                      AND r.ReadingTime >= @StartDate AND r.ReadingTime < @EndDate;", _connection);
                cmd.Parameters.Add("@ZoneId", SqlDbType.Int).Value = zoneId;
                cmd.Parameters.Add("@StartDate", SqlDbType.DateTime2).Value = startDate.Date;
                cmd.Parameters.Add("@EndDate", SqlDbType.DateTime2).Value = endDate.Date.AddDays(1);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally { CloseConnection(); }
        }

        public int RegisterBuilding(Building building)
        {
            string query = @"
                INSERT INTO Building (BuildingName, Address, City)
                VALUES (@BuildingName, @Address, @City);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@BuildingName", SqlDbType.VarChar, 100).Value = building.BuildingName;
                cmd.Parameters.Add("@Address", SqlDbType.VarChar, 200).Value = building.Address;
                cmd.Parameters.Add("@City", SqlDbType.VarChar, 50).Value = (object?)building.City ?? DBNull.Value;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public int RegisterZone(Zone zone)
        {
            string query = @"
                INSERT INTO Zone (BuildingId, ZoneName, FloorNumber)
                VALUES (@BuildingId, @ZoneName, @FloorNumber);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@BuildingId", SqlDbType.Int).Value = zone.BuildingId;
                cmd.Parameters.Add("@ZoneName", SqlDbType.VarChar, 100).Value = zone.ZoneName;
                cmd.Parameters.Add("@FloorNumber", SqlDbType.Int).Value = (object?)zone.FloorNumber ?? DBNull.Value;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public int RegisterDevice(Device device)
        {
            string query = @"
                INSERT INTO Device (ZoneId, DeviceName, DeviceType, SerialNumber, DeviceStatus, InstallationDate)
                VALUES (@ZoneId, @DeviceName, @DeviceType, @SerialNumber, @DeviceStatus, @InstallationDate);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@ZoneId", SqlDbType.Int).Value = device.ZoneId;
                cmd.Parameters.Add("@DeviceName", SqlDbType.VarChar, 100).Value = device.DeviceName;
                cmd.Parameters.Add("@DeviceType", SqlDbType.VarChar, 50).Value = device.DeviceType;
                cmd.Parameters.Add("@SerialNumber", SqlDbType.VarChar, 100).Value = device.SerialNumber;
                cmd.Parameters.Add("@DeviceStatus", SqlDbType.VarChar, 20).Value = (object?)device.DeviceStatus ?? "Online";
                cmd.Parameters.Add("@InstallationDate", SqlDbType.Date).Value = (object?)device.InstallationDate ?? DBNull.Value;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public int AddReading(Reading reading)
        {
            const string insertReading = @"
                INSERT INTO dbo.Reading (DeviceId, ReadingValue, Unit, ReadingTime)
                VALUES (@DeviceId, @ReadingValue, @Unit, COALESCE(@ReadingTime, SYSDATETIME()));
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlTransaction transaction = _connection.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    using SqlCommand cmd = new SqlCommand(insertReading, _connection, transaction);
                    cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                    SqlParameter valueParam = cmd.Parameters.Add("@ReadingValue", SqlDbType.Decimal);
                    valueParam.Precision = 12;
                    valueParam.Scale = 2;
                    valueParam.Value = reading.ReadingValue;
                    cmd.Parameters.Add("@Unit", SqlDbType.VarChar, 20).Value = reading.Unit;
                    cmd.Parameters.Add("@ReadingTime", SqlDbType.DateTime2).Value = (object?)reading.ReadingTime ?? DBNull.Value;
                    int readingId = Convert.ToInt32(cmd.ExecuteScalar());

                    using SqlCommand updateDevice = new SqlCommand(@"
                        UPDATE dbo.Device
                        SET DeviceStatus = CASE
                            WHEN COALESCE(@ReadingTime, SYSDATETIME()) >= DATEADD(MINUTE, -30, SYSDATETIME())
                             AND COALESCE(@ReadingTime, SYSDATETIME()) <= SYSDATETIME() THEN 'Online'
                            ELSE DeviceStatus
                        END
                        WHERE DeviceId = @DeviceId;", _connection, transaction);
                    updateDevice.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                    updateDevice.Parameters.Add("@ReadingTime", SqlDbType.DateTime2).Value = (object?)reading.ReadingTime ?? DBNull.Value;
                    updateDevice.ExecuteNonQuery();

                    var rules = new List<(int RuleId, decimal? Minimum, decimal? Maximum, string RuleName)>();
                    using (SqlCommand ruleCmd = new SqlCommand(@"
                        SELECT r.RuleId, r.MinimumValue, r.MaximumValue, r.RuleName
                        FROM dbo.ThresholdRule AS r
                        INNER JOIN dbo.DeviceThresholdRule AS dtr ON dtr.RuleId = r.RuleId
                        WHERE dtr.DeviceId = @DeviceId
                          AND r.MetricType = @MetricType
                          AND r.RuleStatus = 'Active'
                        ORDER BY r.RuleId;", _connection, transaction))
                    {
                        ruleCmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                        ruleCmd.Parameters.Add("@MetricType", SqlDbType.VarChar, 50).Value = reading.Unit.Equals("kWh", StringComparison.OrdinalIgnoreCase) ? "Power" : "Temperature";
                        using SqlDataReader reader = ruleCmd.ExecuteReader();
                        while (reader.Read())
                        {
                            rules.Add((reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                                reader.IsDBNull(2) ? null : reader.GetDecimal(2), reader.GetString(3)));
                        }
                    }

                    foreach (var rule in rules)
                    {
                        bool breached = (rule.Minimum.HasValue && reading.ReadingValue < rule.Minimum.Value) ||
                                        (rule.Maximum.HasValue && reading.ReadingValue > rule.Maximum.Value);
                        if (!breached)
                            continue;

                        using (SqlCommand duplicateCheck = new SqlCommand(@"
                            SELECT TOP (1) AlertId
                            FROM dbo.Alert WITH (UPDLOCK, HOLDLOCK)
                            WHERE DeviceId = @DeviceId
                              AND RuleId = @RuleId
                              AND CreatedAt >= DATEADD(MINUTE, -5, SYSDATETIME());", _connection, transaction))
                        {
                            duplicateCheck.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                            duplicateCheck.Parameters.Add("@RuleId", SqlDbType.Int).Value = rule.RuleId;
                            if (duplicateCheck.ExecuteScalar() != null)
                                continue;
                        }

                        string message = $"Threshold rule '{rule.RuleName}' breached by Device {reading.DeviceId}. Value: {reading.ReadingValue} {reading.Unit}";
                        using SqlCommand alertCmd = new SqlCommand(@"
                            INSERT INTO dbo.Alert (DeviceId, ReadingId, RuleId, AlertMessage, Severity, AlertStatus)
                            VALUES (@DeviceId, @ReadingId, @RuleId, @AlertMessage, 'High', 'Open');", _connection, transaction);
                        alertCmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                        alertCmd.Parameters.Add("@ReadingId", SqlDbType.Int).Value = readingId;
                        alertCmd.Parameters.Add("@RuleId", SqlDbType.Int).Value = rule.RuleId;
                        alertCmd.Parameters.Add("@AlertMessage", SqlDbType.VarChar, 300).Value = message;
                        alertCmd.ExecuteNonQuery();
                    }

                    transaction.Commit();
                    return readingId;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                CloseConnection();
            }
        }

        public int DefineThresholdRule(ThresholdRule rule)
        {
            string query = @"
                INSERT INTO ThresholdRule (RuleName, MetricType, MinimumValue, MaximumValue, Unit, RuleStatus)
                VALUES (@RuleName, @MetricType, @MinimumValue, @MaximumValue, @Unit, @RuleStatus);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@RuleName", SqlDbType.VarChar, 100).Value = rule.RuleName;
                cmd.Parameters.Add("@MetricType", SqlDbType.VarChar, 50).Value = rule.MetricType;

                SqlParameter minParam = cmd.Parameters.Add("@MinimumValue", SqlDbType.Decimal);
                minParam.Precision = 10;
                minParam.Scale = 2;
                minParam.Value = (object?)rule.MinimumValue ?? DBNull.Value;

                SqlParameter maxParam = cmd.Parameters.Add("@MaximumValue", SqlDbType.Decimal);
                maxParam.Precision = 10;
                maxParam.Scale = 2;
                maxParam.Value = (object?)rule.MaximumValue ?? DBNull.Value;

                cmd.Parameters.Add("@Unit", SqlDbType.VarChar, 20).Value = rule.Unit;
                cmd.Parameters.Add("@RuleStatus", SqlDbType.VarChar, 20).Value = (object?)rule.RuleStatus ?? "Active";
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public void AssignThresholdRuleToDevice(int deviceId, int ruleId)
        {
            string query = "INSERT INTO DeviceThresholdRule (DeviceId, RuleId) VALUES (@DeviceId, @RuleId);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = deviceId;
                cmd.Parameters.Add("@RuleId", SqlDbType.Int).Value = ruleId;
                cmd.ExecuteNonQuery();
            }
            finally
            {
                CloseConnection();
            }
        }

        public List<Alert> GetAllAlerts()
        {
            List<Alert> alerts = new List<Alert>();
            string query = @"
                SELECT AlertId, DeviceId, ReadingId, RuleId, AlertMessage, Severity, AlertStatus, CreatedAt
                FROM Alert
                ORDER BY CreatedAt DESC;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    alerts.Add(new Alert(
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        reader.GetString(4),
                        reader.GetString(5),
                        reader.IsDBNull(6) ? null : reader.GetString(6),
                        reader.IsDBNull(7) ? null : reader.GetDateTime(7)
                    ));
                }
                return alerts;
            }
            finally
            {
                CloseConnection();
            }
        }

        public int CreateWorkOrder(WorkOrder workOrder)
        {
            string query = @"
                INSERT INTO dbo.WorkOrder (DeviceId, TechnicianId, IssueDescription, WorkOrderStatus)
                VALUES (@DeviceId, NULL, @IssueDescription, 'Open');
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = workOrder.DeviceId;
                cmd.Parameters.Add("@IssueDescription", SqlDbType.VarChar, 300).Value = workOrder.IssueDescription;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public void AssignWorkOrder(int workOrderId, int technicianId)
        {
            try
            {
                OpenConnection();
                using SqlTransaction transaction = _connection.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    string? technicianStatus;
                    using (SqlCommand technicianCmd = new SqlCommand(@"
                        SELECT TechnicianStatus
                        FROM dbo.Technician WITH (UPDLOCK, HOLDLOCK)
                        WHERE TechnicianId = @TechnicianId;", _connection, transaction))
                    {
                        technicianCmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = technicianId;
                        technicianStatus = technicianCmd.ExecuteScalar() as string;
                    }

                    if (technicianStatus == null)
                        throw new RecordNotFoundException($"Technician {technicianId} not found.");
                    if (!technicianStatus.Equals("Active", StringComparison.OrdinalIgnoreCase))
                        throw new TechnicianUnavailableException($"Technician {technicianId} is not active/available (status: '{technicianStatus}').");

                    string? workOrderStatus;
                    using (SqlCommand orderCmd = new SqlCommand(@"
                        SELECT WorkOrderStatus
                        FROM dbo.WorkOrder WITH (UPDLOCK, HOLDLOCK)
                        WHERE WorkOrderId = @WorkOrderId;", _connection, transaction))
                    {
                        orderCmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                        workOrderStatus = orderCmd.ExecuteScalar() as string;
                    }

                    if (workOrderStatus == null)
                        throw new RecordNotFoundException($"Work order {workOrderId} not found.");
                    if (!workOrderStatus.Equals("Open", StringComparison.OrdinalIgnoreCase))
                        throw new ValidationException($"Work order {workOrderId} cannot be assigned because its status is '{workOrderStatus}'.");

                    using (SqlCommand busyCmd = new SqlCommand(@"
                        SELECT COUNT(1)
                        FROM dbo.WorkOrder WITH (UPDLOCK, HOLDLOCK)
                        WHERE TechnicianId = @TechnicianId AND WorkOrderStatus = 'Assigned';", _connection, transaction))
                    {
                        busyCmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = technicianId;
                        if (Convert.ToInt32(busyCmd.ExecuteScalar()) > 0)
                            throw new TechnicianUnavailableException($"Technician {technicianId} already has an assigned work order.");
                    }

                    using SqlCommand updateCmd = new SqlCommand(@"
                        UPDATE dbo.WorkOrder
                        SET TechnicianId = @TechnicianId, WorkOrderStatus = 'Assigned'
                        WHERE WorkOrderId = @WorkOrderId AND WorkOrderStatus = 'Open';", _connection, transaction);
                    updateCmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = technicianId;
                    updateCmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                    if (updateCmd.ExecuteNonQuery() != 1)
                        throw new ValidationException($"Work order {workOrderId} is no longer open.");

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                CloseConnection();
            }
        }

        public void CloseWorkOrder(int workOrderId)
        {
            try
            {
                OpenConnection();
                using SqlTransaction transaction = _connection.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    using SqlCommand updateCmd = new SqlCommand(@"
                        UPDATE dbo.WorkOrder
                        SET WorkOrderStatus = 'Closed', ClosedAt = SYSDATETIME()
                        WHERE WorkOrderId = @WorkOrderId AND WorkOrderStatus = 'Assigned';", _connection, transaction);
                    updateCmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                    if (updateCmd.ExecuteNonQuery() != 1)
                    {
                        using SqlCommand statusCmd = new SqlCommand(
                            "SELECT WorkOrderStatus FROM dbo.WorkOrder WHERE WorkOrderId = @WorkOrderId;", _connection, transaction);
                        statusCmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                        string? status = statusCmd.ExecuteScalar() as string;
                        if (status == null)
                            throw new RecordNotFoundException($"Work order {workOrderId} not found.");
                        throw new ValidationException($"Work order {workOrderId} cannot be closed because its status is '{status}'.");
                    }
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                CloseConnection();
            }
        }

        public decimal CalculateEnergyConsumption(int zoneId, DateTime startDate, DateTime endDate)
        {
            string query = @"
                SELECT COALESCE(SUM(r.ReadingValue), 0)
                FROM Reading r
                INNER JOIN Device d ON r.DeviceId = d.DeviceId
                WHERE d.ZoneId = @ZoneId
                  AND d.DeviceType = 'Power'
                  AND r.Unit = 'kWh'
                  AND r.ReadingTime >= @StartDate
                  AND r.ReadingTime < @EndDate;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@ZoneId", SqlDbType.Int).Value = zoneId;
                cmd.Parameters.Add("@StartDate", SqlDbType.DateTime2).Value = startDate.Date;
                cmd.Parameters.Add("@EndDate", SqlDbType.DateTime2).Value = endDate.Date.AddDays(1);
                return Convert.ToDecimal(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public int MarkOfflineDevices()
        {
            string query = @"
                UPDATE dbo.Device
                SET DeviceStatus = 'Offline'
                WHERE ISNULL(DeviceStatus, '') <> 'Offline'
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM dbo.Reading AS r
                      WHERE r.DeviceId = Device.DeviceId
                        AND r.ReadingTime >= DATEADD(MINUTE, -30, SYSDATETIME())
                        AND r.ReadingTime <= SYSDATETIME()
                  );";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                return cmd.ExecuteNonQuery();
            }
            finally
            {
                CloseConnection();
            }
        }

        public List<EnergyPerZone> GetEnergyPerZonePerDay(DateTime date)
        {
            List<EnergyPerZone> list = new List<EnergyPerZone>();
            string query = @"
                SELECT b.BuildingName,
                       z.ZoneName,
                       CAST(r.ReadingTime AS DATE) AS ReadingDate,
                       SUM(r.ReadingValue) AS TotalEnergy
                FROM dbo.Reading AS r
                INNER JOIN dbo.Device AS d ON d.DeviceId = r.DeviceId
                INNER JOIN dbo.Zone AS z ON z.ZoneId = d.ZoneId
                INNER JOIN dbo.Building AS b ON b.BuildingId = z.BuildingId
                WHERE d.DeviceType = 'Power'
                  AND r.Unit = 'kWh'
                  AND r.ReadingTime >= @ReadingDate
                  AND r.ReadingTime < DATEADD(DAY, 1, @ReadingDate)
                GROUP BY b.BuildingName, z.ZoneName, CAST(r.ReadingTime AS DATE)
                ORDER BY b.BuildingName, z.ZoneName;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@ReadingDate", SqlDbType.Date).Value = date.Date;
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new EnergyPerZone(
                        reader.GetString(0),
                        reader.GetString(1),
                        reader.IsDBNull(2) ? null : reader.GetDateTime(2),
                        reader.IsDBNull(3) ? null : reader.GetDecimal(3)
                    ));
                }
                return list;
            }
            finally
            {
                CloseConnection();
            }
        }

        public List<Device> GetOfflineDevices()
        {
            List<Device> list = new List<Device>();
            try
            {
                OpenConnection();
                using SqlTransaction transaction = _connection.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    using (SqlCommand refreshCmd = new SqlCommand(@"
                        UPDATE dbo.Device
                        SET DeviceStatus = 'Offline'
                        WHERE ISNULL(DeviceStatus, '') <> 'Offline'
                          AND NOT EXISTS
                          (
                              SELECT 1 FROM dbo.Reading AS r
                              WHERE r.DeviceId = dbo.Device.DeviceId
                                AND r.ReadingTime >= DATEADD(MINUTE, -30, SYSDATETIME())
                                AND r.ReadingTime <= SYSDATETIME()
                          );", _connection, transaction))
                    {
                        refreshCmd.ExecuteNonQuery();
                    }

                    using SqlCommand cmd = new SqlCommand(@"
                        SELECT DeviceId, ZoneId, DeviceName, DeviceType, SerialNumber, DeviceStatus, InstallationDate
                        FROM dbo.Device
                        WHERE DeviceStatus = 'Offline'
                        ORDER BY DeviceName;", _connection, transaction);
                    using SqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        list.Add(new Device(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                            reader.GetString(3), reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetString(5),
                            reader.IsDBNull(6) ? null : reader.GetDateTime(6)));
                    }
                    reader.Close();
                    transaction.Commit();
                    return list;
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            finally
            {
                CloseConnection();
            }
        }

        public List<WorkOrderStatusReport> GetWorkOrderStatusReport()
        {
            List<WorkOrderStatusReport> report = new List<WorkOrderStatusReport>();
            const string query = @"
                SELECT WorkOrderStatus, COUNT(*) AS TotalCount
                FROM WorkOrder
                GROUP BY WorkOrderStatus
                ORDER BY WorkOrderStatus;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    report.Add(new WorkOrderStatusReport(reader.GetString(0), reader.GetInt32(1)));
                }
                return report;
            }
            finally
            {
                CloseConnection();
            }
        }

        public List<WorkOrder> GetWorkOrdersByStatus(string status)
        {
            List<WorkOrder> list = new List<WorkOrder>();
            string query = @"
                SELECT w.WorkOrderId, w.DeviceId, w.TechnicianId, w.IssueDescription,
                       w.WorkOrderStatus, w.CreatedAt, w.ClosedAt, t.TechnicianName, d.DeviceName
                FROM dbo.WorkOrder AS w
                INNER JOIN dbo.Device AS d ON d.DeviceId = w.DeviceId
                LEFT JOIN dbo.Technician AS t ON t.TechnicianId = w.TechnicianId
                WHERE w.WorkOrderStatus = @Status
                ORDER BY w.CreatedAt DESC;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 30).Value = status;
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    WorkOrder workOrder = new WorkOrder(
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        reader.GetString(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4),
                        reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                        reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                        reader.IsDBNull(7) ? null : reader.GetString(7)
                    );
                    workOrder.DeviceName = reader.GetString(8);
                    list.Add(workOrder);
                }
                return list;
            }
            finally
            {
                CloseConnection();
            }
        }
    }
}
