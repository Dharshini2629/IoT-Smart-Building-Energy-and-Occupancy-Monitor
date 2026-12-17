
using System;

namespace IoTSmartBuilding.Entities
{
    public class EnergyPerZone
    {
        private string buildingName;
        private string zoneName;
        private DateTime? readingDate;
        private decimal? totalEnergy;

        public EnergyPerZone()
        {
            buildingName = string.Empty;
            zoneName = string.Empty;
            readingDate = null;
            totalEnergy = null;
        }

        public EnergyPerZone(string buildingName,
            string zoneName, DateTime? readingDate,
            decimal? totalEnergy)
        {
            this.buildingName = buildingName;
            this.zoneName = zoneName;
            this.readingDate = readingDate;
            this.totalEnergy = totalEnergy;
        }

        public string BuildingName
        {
            get { return buildingName; }
            set { buildingName = value; }
        }

        public string ZoneName
        {
            get { return zoneName; }
            set { zoneName = value; }
        }

        public DateTime? ReadingDate
        {
            get { return readingDate; }
            set { readingDate = value; }
        }

        public decimal? TotalEnergy
        {
            get { return totalEnergy; }
            set { totalEnergy = value; }
        }
    }
}
