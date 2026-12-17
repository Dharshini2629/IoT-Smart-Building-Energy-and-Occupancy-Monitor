
namespace IoTSmartBuilding.Entities
{
    public class ThresholdRule
    {
        private int ruleId;
        private string ruleName;
        private string metricType;
        private decimal? minimumValue;
        private decimal? maximumValue;
        private string unit;
        private string? ruleStatus;

        public ThresholdRule()
        {
            ruleId = 0;
            ruleName = string.Empty;
            metricType = string.Empty;
            minimumValue = null;
            maximumValue = null;
            unit = string.Empty;
            ruleStatus = null;
        }

        public ThresholdRule(int ruleId, string ruleName,
            string metricType, decimal? minimumValue,
            decimal? maximumValue, string unit, string? ruleStatus)
        {
            this.ruleId = ruleId;
            this.ruleName = ruleName;
            this.metricType = metricType;
            this.minimumValue = minimumValue;
            this.maximumValue = maximumValue;
            this.unit = unit;
            this.ruleStatus = ruleStatus;
        }

        public int RuleId
        {
            get { return ruleId; }
            set { ruleId = value; }
        }

        public string RuleName
        {
            get { return ruleName; }
            set { ruleName = value; }
        }

        public string MetricType
        {
            get { return metricType; }
            set { metricType = value; }
        }

        public decimal? MinimumValue
        {
            get { return minimumValue; }
            set { minimumValue = value; }
        }

        public decimal? MaximumValue
        {
            get { return maximumValue; }
            set { maximumValue = value; }
        }

        public string Unit
        {
            get { return unit; }
            set { unit = value; }
        }

        public string? RuleStatus
        {
            get { return ruleStatus; }
            set { ruleStatus = value; }
        }
    }
}
