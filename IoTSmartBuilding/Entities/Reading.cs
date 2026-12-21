
using System;

namespace IoTSmartBuilding.Entities
{
    public class Reading
    {
        private int readingId;
        private int deviceId;
        private decimal readingValue;
        private string unit;
        private DateTime? readingTime;
        private string? deviceName;

        public Reading()
        {
            readingId = 0;
            deviceId = 0;
            readingValue = 0;
            unit = string.Empty;
            readingTime = null;
            deviceName = null;
        }

        public Reading(int readingId, int deviceId,
            decimal readingValue, string unit, DateTime? readingTime)
        {
            this.readingId = readingId;
            this.deviceId = deviceId;
            this.readingValue = readingValue;
            this.unit = unit;
            this.readingTime = readingTime;
        }

        public int ReadingId
        {
            get { return readingId; }
            set { readingId = value; }
        }

        public int DeviceId
        {
            get { return deviceId; }
            set { deviceId = value; }
        }

        public decimal ReadingValue
        {
            get { return readingValue; }
            set { readingValue = value; }
        }

        public string Unit
        {
            get { return unit; }
            set { unit = value; }
        }

        public DateTime? ReadingTime
        {
            get { return readingTime; }
            set { readingTime = value; }
        }

        public string? DeviceName
        {
            get { return deviceName; }
            set { deviceName = value; }
        }
    }
}
