using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using IoTSmartBuilding.Entities;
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
            string query = @"
                INSERT INTO Reading (DeviceId, ReadingValue, Unit, ReadingTime)
                VALUES (@DeviceId, @ReadingValue, @Unit, COALESCE(@ReadingTime, SYSDATETIME()));
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlTransaction transaction = _connection.BeginTransaction();
                try
                {
                    using SqlCommand cmd = new SqlCommand(query, _connection, transaction);
                    cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;

                    SqlParameter valueParam = cmd.Parameters.Add("@ReadingValue", SqlDbType.Decimal);
                    valueParam.Precision = 12;
                    valueParam.Scale = 2;
                    valueParam.Value = reading.ReadingValue;

                    cmd.Parameters.Add("@Unit", SqlDbType.VarChar, 20).Value = reading.Unit;
                    cmd.Parameters.Add("@ReadingTime", SqlDbType.DateTime2).Value = (object?)reading.ReadingTime ?? DBNull.Value;
                    int readingId = Convert.ToInt32(cmd.ExecuteScalar());

                    using SqlCommand updateDevice = new SqlCommand(@"
                        UPDATE Device
                        SET DeviceStatus = CASE
                            WHEN COALESCE(@ReadingTime, SYSDATETIME()) >= DATEADD(MINUTE, -30, SYSDATETIME()) THEN 'Online'
                            ELSE DeviceStatus
                        END
                        WHERE DeviceId = @DeviceId;", _connection, transaction);
                    updateDevice.Parameters.Add("@DeviceId", SqlDbType.Int).Value = reading.DeviceId;
                    updateDevice.Parameters.Add("@ReadingTime", SqlDbType.DateTime2).Value = (object?)reading.ReadingTime ?? DBNull.Value;
                    updateDevice.ExecuteNonQuery();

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
                INSERT INTO WorkOrder (DeviceId, TechnicianId, IssueDescription, WorkOrderStatus)
                VALUES (@DeviceId, @TechnicianId, @IssueDescription, @WorkOrderStatus);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@DeviceId", SqlDbType.Int).Value = workOrder.DeviceId;
                cmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = (object?)workOrder.TechnicianId ?? DBNull.Value;
                cmd.Parameters.Add("@IssueDescription", SqlDbType.VarChar, 300).Value = workOrder.IssueDescription;
                cmd.Parameters.Add("@WorkOrderStatus", SqlDbType.VarChar, 30).Value = (object?)workOrder.WorkOrderStatus ?? "Open";
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
            finally
            {
                CloseConnection();
            }
        }

        public void AssignWorkOrder(int workOrderId, int technicianId)
        {
            string query = @"
                UPDATE WorkOrder
                SET TechnicianId = @TechnicianId,
                    WorkOrderStatus = 'Assigned'
                WHERE WorkOrderId = @WorkOrderId;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@TechnicianId", SqlDbType.Int).Value = technicianId;
                cmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                cmd.ExecuteNonQuery();
            }
            finally
            {
                CloseConnection();
            }
        }

        public void CloseWorkOrder(int workOrderId)
        {
            string query = @"
                UPDATE WorkOrder
                SET WorkOrderStatus = 'Closed',
                    ClosedAt = SYSDATETIME()
                WHERE WorkOrderId = @WorkOrderId;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@WorkOrderId", SqlDbType.Int).Value = workOrderId;
                cmd.ExecuteNonQuery();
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
                UPDATE Device
                SET DeviceStatus = 'Offline'
                WHERE ISNULL(DeviceStatus, '') <> 'Offline'
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM Reading r
                      WHERE r.DeviceId = Device.DeviceId
                        AND r.ReadingTime >= DATEADD(MINUTE, -30, SYSDATETIME())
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
                SELECT BuildingName, ZoneName, ReadingDate, TotalEnergy
                FROM vw_EnergyPerZone
                WHERE ReadingDate = @ReadingDate
                ORDER BY BuildingName, ZoneName;";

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
            string query = @"
                SELECT DeviceId, ZoneId, DeviceName, DeviceType, SerialNumber, DeviceStatus, InstallationDate
                FROM Device
                WHERE DeviceStatus = 'Offline'
                ORDER BY DeviceName;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new Device(
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        reader.GetString(4),
                        reader.IsDBNull(5) ? null : reader.GetString(5),
                        reader.IsDBNull(6) ? null : reader.GetDateTime(6)
                    ));
                }
                return list;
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
                SELECT WorkOrderId, DeviceId, TechnicianId, IssueDescription, WorkOrderStatus, CreatedAt, ClosedAt
                FROM WorkOrder
                WHERE WorkOrderStatus = @Status
                ORDER BY CreatedAt DESC;";

            try
            {
                OpenConnection();
                using SqlCommand cmd = new SqlCommand(query, _connection);
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 30).Value = status;
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new WorkOrder(
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        reader.GetString(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4),
                        reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                        reader.IsDBNull(6) ? null : reader.GetDateTime(6)
                    ));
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
