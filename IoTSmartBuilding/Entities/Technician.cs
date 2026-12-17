
namespace IoTSmartBuilding.Entities
{
    public class Technician
    {
        private int technicianId;
        private string technicianName;
        private string email;
        private string? phone;
        private string? specialization;
        private string? technicianStatus;

        public Technician()
        {
            technicianId = 0;
            technicianName = string.Empty;
            email = string.Empty;
            phone = null;
            specialization = null;
            technicianStatus = null;
        }

        public Technician(int technicianId, string technicianName,
            string email, string? phone, string? specialization,
            string? technicianStatus)
        {
            this.technicianId = technicianId;
            this.technicianName = technicianName;
            this.email = email;
            this.phone = phone;
            this.specialization = specialization;
            this.technicianStatus = technicianStatus;
        }

        public int TechnicianId
        {
            get { return technicianId; }
            set { technicianId = value; }
        }

        public string TechnicianName
        {
            get { return technicianName; }
            set { technicianName = value; }
        }

        public string Email
        {
            get { return email; }
            set { email = value; }
        }

        public string? Phone
        {
            get { return phone; }
            set { phone = value; }
        }

        public string? Specialization
        {
            get { return specialization; }
            set { specialization = value; }
        }

        public string? TechnicianStatus
        {
            get { return technicianStatus; }
            set { technicianStatus = value; }
        }
    }
}
