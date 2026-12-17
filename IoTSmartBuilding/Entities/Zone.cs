
using System;

namespace IoTSmartBuilding.Entities
{
    public class Zone
    {
        private int zoneId;
        private int buildingId;
        private string zoneName;
        private int? floorNumber;
        private DateTime? createdAt;

        public Zone()
        {
            zoneId = 0;
            buildingId = 0;
            zoneName = string.Empty;
            floorNumber = null;
            createdAt = null;
        }

        public Zone(int zoneId, int buildingId,
            string zoneName, int? floorNumber, DateTime? createdAt)
        {
            this.zoneId = zoneId;
            this.buildingId = buildingId;
            this.zoneName = zoneName;
            this.floorNumber = floorNumber;
            this.createdAt = createdAt;
        }

        public int ZoneId
        {
            get { return zoneId; }
            set { zoneId = value; }
        }

        public int BuildingId
        {
            get { return buildingId; }
            set { buildingId = value; }
        }

        public string ZoneName
        {
            get { return zoneName; }
            set { zoneName = value; }
        }

        public int? FloorNumber
        {
            get { return floorNumber; }
            set { floorNumber = value; }
        }

        public DateTime? CreatedAt
        {
            get { return createdAt; }
            set { createdAt = value; }
        }
    }
}
