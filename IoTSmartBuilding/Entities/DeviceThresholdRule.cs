
using System;

namespace IoTSmartBuilding.Entities
{
    public class DeviceThresholdRule
    {
        private int deviceId;
        private int ruleId;
        private DateTime? assignedAt;

        public DeviceThresholdRule()
        {
            deviceId = 0;
            ruleId = 0;
            assignedAt = null;
        }

        public DeviceThresholdRule(int deviceId,
            int ruleId, DateTime? assignedAt)
        {
            this.deviceId = deviceId;
            this.ruleId = ruleId;
            this.assignedAt = assignedAt;
        }

        public int DeviceId
        {
            get { return deviceId; }
            set { deviceId = value; }
        }

        public int RuleId
        {
            get { return ruleId; }
            set { ruleId = value; }
        }

        public DateTime? AssignedAt
        {
            get { return assignedAt; }
            set { assignedAt = value; }
        }
    }
}
