
using System;

namespace IoTSmartBuilding.Entities
{
    public class Alert
    {
        private int alertId;
        private int deviceId;
        private int? readingId;
        private int? ruleId;
        private string alertMessage;
        private string severity;
        private string? alertStatus;
        private DateTime? createdAt;

        public Alert()
        {
            alertId = 0;
            deviceId = 0;
            readingId = null;
            ruleId = null;
            alertMessage = string.Empty;
            severity = string.Empty;
            alertStatus = null;
            createdAt = null;
        }

        public Alert(int alertId, int deviceId,
            int? readingId, int? ruleId, string alertMessage,
            string severity, string? alertStatus, DateTime? createdAt)
        {
            this.alertId = alertId;
            this.deviceId = deviceId;
            this.readingId = readingId;
            this.ruleId = ruleId;
            this.alertMessage = alertMessage;
            this.severity = severity;
            this.alertStatus = alertStatus;
            this.createdAt = createdAt;
        }

        public int AlertId
        {
            get { return alertId; }
            set { alertId = value; }
        }

        public int DeviceId
        {
            get { return deviceId; }
            set { deviceId = value; }
        }

        public int? ReadingId
        {
            get { return readingId; }
            set { readingId = value; }
        }

        public int? RuleId
        {
            get { return ruleId; }
            set { ruleId = value; }
        }

        public string AlertMessage
        {
            get { return alertMessage; }
            set { alertMessage = value; }
        }

        public string Severity
        {
            get { return severity; }
            set { severity = value; }
        }

        public string? AlertStatus
        {
            get { return alertStatus; }
            set { alertStatus = value; }
        }

        public DateTime? CreatedAt
        {
            get { return createdAt; }
            set { createdAt = value; }
        }
    }
}
