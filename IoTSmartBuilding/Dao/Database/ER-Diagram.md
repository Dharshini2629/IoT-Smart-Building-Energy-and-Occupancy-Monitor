# IoT Smart Building ER Diagram

```mermaid
erDiagram
	Building ||--o{ Zone : contains
	Zone ||--o{ Device : contains
	Device ||--o{ Reading : records
	Device ||--o{ Alert : raises
	ThresholdRule ||--o{ Alert : triggers
	Device ||--o{ DeviceThresholdRule : uses
	ThresholdRule ||--o{ DeviceThresholdRule : assigned_to
	Device ||--o{ WorkOrder : requires
	Technician ||--o{ WorkOrder : handles

	Building {
		int BuildingId PK
		varchar BuildingName
		varchar Address
		varchar City
	}
	Zone {
		int ZoneId PK
		int BuildingId FK
		varchar ZoneName
		int FloorNumber
	}
	Device {
		int DeviceId PK
		int ZoneId FK
		varchar DeviceName
		varchar DeviceType
		varchar SerialNumber UK
		varchar DeviceStatus
	}
	Reading {
		int ReadingId PK
		int DeviceId FK
		decimal ReadingValue
		varchar Unit
		datetime2 ReadingTime
	}
	ThresholdRule {
		int RuleId PK
		varchar RuleName
		varchar MetricType
		decimal MinimumValue
		decimal MaximumValue
		varchar Unit
	}
	DeviceThresholdRule {
		int DeviceId PK, FK
		int RuleId PK, FK
	}
	Alert {
		int AlertId PK
		int DeviceId FK
		int ReadingId FK
		int RuleId FK
		varchar AlertMessage
		datetime2 CreatedAt
	}
	WorkOrder {
		int WorkOrderId PK
		int DeviceId FK
		int TechnicianId FK
		varchar IssueDescription
		varchar WorkOrderStatus
		datetime2 CreatedAt
		datetime2 ClosedAt
	}
	Technician {
		int TechnicianId PK
		varchar TechnicianName
		varchar Email UK
		varchar TechnicianStatus
	}
```
