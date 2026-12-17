
using System;

namespace IoTSmartBuilding.Entities
{
    public class Building
    {
        private int buildingId;
        private string buildingName;
        private string address;
        private string? city;
        private DateTime? createdAt;

        public Building()
        {
            buildingId = 0;
            buildingName = string.Empty;
            address = string.Empty;
            city = null;
            createdAt = null;
        }

        public Building(int buildingId, string buildingName,
            string address, string? city, DateTime? createdAt)
        {
            this.buildingId = buildingId;
            this.buildingName = buildingName;
            this.address = address;
            this.city = city;
            this.createdAt = createdAt;
        }

        public int BuildingId
        {
            get { return buildingId; }
            set { buildingId = value; }
        }

        public string BuildingName
        {
            get { return buildingName; }
            set { buildingName = value; }
        }

        public string Address
        {
            get { return address; }
            set { address = value; }
        }

        public string? City
        {
            get { return city; }
            set { city = value; }
        }

        public DateTime? CreatedAt
        {
            get { return createdAt; }
            set { createdAt = value; }
        }
    }
}
