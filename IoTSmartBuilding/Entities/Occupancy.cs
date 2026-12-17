
using System;

namespace IoTSmartBuilding.Entities
{
    public class Occupancy
    {
        private int occupancyId;
        private int sensorId;
        private int occupancyCount;
        private DateTime recordedAt;

        // Default Constructor
        public Occupancy()
        {
            occupancyId = 0;
            sensorId = 0;
            occupancyCount = 0;
            recordedAt = DateTime.Now;
        }

        // Parameterised Constructor
        public Occupancy(int occupancyId, int sensorId,
            int occupancyCount, DateTime recordedAt)
        {
            this.occupancyId = occupancyId;
            this.sensorId = sensorId;
            this.occupancyCount = occupancyCount;
            this.recordedAt = recordedAt;
        }

        public int OccupancyId
        {
            get { return occupancyId; }
            set { occupancyId = value; }
        }

        public int SensorId
        {
            get { return sensorId; }
            set { sensorId = value; }
        }

        public int OccupancyCount
        {
            get { return occupancyCount; }
            set { occupancyCount = value; }
        }

        public DateTime RecordedAt
        {
            get { return recordedAt; }
            set { recordedAt = value; }
        }
    }
}
