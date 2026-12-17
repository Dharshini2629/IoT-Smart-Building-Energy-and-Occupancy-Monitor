
using System;

namespace IoTSmartBuilding.Entities
{
    public class EnergyConsumption
    {
        private int energyConsumptionId;
        private int buildingId;
        private decimal energyConsumedKwh;
        private DateTime recordedAt;

        // Default Constructor
        public EnergyConsumption()
        {
            energyConsumptionId = 0;
            buildingId = 0;
            energyConsumedKwh = 0;
            recordedAt = DateTime.Now;
        }

        // Parameterised Constructor
        public EnergyConsumption(int energyConsumptionId,
            int buildingId, decimal energyConsumedKwh,
            DateTime recordedAt)
        {
            this.energyConsumptionId = energyConsumptionId;
            this.buildingId = buildingId;
            this.energyConsumedKwh = energyConsumedKwh;
            this.recordedAt = recordedAt;
        }

        public int EnergyConsumptionId
        {
            get { return energyConsumptionId; }
            set { energyConsumptionId = value; }
        }

        public int BuildingId
        {
            get { return buildingId; }
            set { buildingId = value; }
        }

        public decimal EnergyConsumedKwh
        {
            get { return energyConsumedKwh; }
            set { energyConsumedKwh = value; }
        }

        public DateTime RecordedAt
        {
            get { return recordedAt; }
            set { recordedAt = value; }
        }
    }
}
