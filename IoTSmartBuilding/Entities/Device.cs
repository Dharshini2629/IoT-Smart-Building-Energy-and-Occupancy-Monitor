
using System;

namespace IoTSmartBuilding.Entities
{
    public class Device
    {
        private int deviceId;
        private int zoneId;
        private string deviceName;
        private string deviceType;
        private string serialNumber;
        private string? deviceStatus;
        private DateTime? installationDate;
        private string? zoneName;
        private string? buildingName;

        public Device()
        {
            deviceId = 0;
            zoneId = 0;
            deviceName = string.Empty;
            deviceType = string.Empty;
            serialNumber = string.Empty;
            deviceStatus = null;
            installationDate = null;
            zoneName = null;
            buildingName = null;
        }

        public Device(int deviceId, int zoneId,
            string deviceName, string deviceType,
            string serialNumber, string? deviceStatus,
            DateTime? installationDate)
        {
            this.deviceId = deviceId;
            this.zoneId = zoneId;
            this.deviceName = deviceName;
            this.deviceType = deviceType;
            this.serialNumber = serialNumber;
            this.deviceStatus = deviceStatus;
            this.installationDate = installationDate;
        }

        public int DeviceId
        {
            get { return deviceId; }
            set { deviceId = value; }
        }

        public int ZoneId
        {
            get { return zoneId; }
            set { zoneId = value; }
        }

        public string DeviceName
        {
            get { return deviceName; }
            set { deviceName = value; }
        }

        public string DeviceType
        {
            get { return deviceType; }
            set { deviceType = value; }
        }

        public string SerialNumber
        {
            get { return serialNumber; }
            set { serialNumber = value; }
        }

        public string? DeviceStatus
        {
            get { return deviceStatus; }
            set { deviceStatus = value; }
        }

        public DateTime? InstallationDate
        {
            get { return installationDate; }
            set { installationDate = value; }
        }

        public string? ZoneName
        {
            get { return zoneName; }
            set { zoneName = value; }
        }

        public string? BuildingName
        {
            get { return buildingName; }
            set { buildingName = value; }
        }
    }
}
