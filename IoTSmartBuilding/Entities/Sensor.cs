
using System;

namespace IoTSmartBuilding.Entities
{
    public class Sensor
    {
        private int sensorId;
        private int buildingId;
        private string sensorType;
        private string location;
        private string status;
        private DateTime installedAt;

        // Default Constructor
        public Sensor()
        {
            sensorId = 0;
            buildingId = 0;
            sensorType = string.Empty;
            location = string.Empty;
            status = string.Empty;
            installedAt = DateTime.Now;
        }

        // Parameterised Constructor
        public Sensor(int sensorId, int buildingId,
            string sensorType, string location,
            string status, DateTime installedAt)
        {
            this.sensorId = sensorId;
            this.buildingId = buildingId;
            this.sensorType = sensorType;
            this.location = location;
            this.status = status;
            this.installedAt = installedAt;
        }

        public int SensorId
        {
            get { return sensorId; }
            set { sensorId = value; }
        }

        public int BuildingId
        {
            get { return buildingId; }
            set { buildingId = value; }
        }

        public string SensorType
        {
            get { return sensorType; }
            set { sensorType = value; }
        }

        public string Location
        {
            get { return location; }
            set { location = value; }
        }

        public string Status
        {
            get { return status; }
            set { status = value; }
        }

        public DateTime InstalledAt
        {
            get { return installedAt; }
            set { installedAt = value; }
        }
    }
}
