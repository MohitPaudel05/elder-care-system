using ElderCare.Domain.Common;
using ElderCare.Domain.Enums;

namespace ElderCare.Domain.Entities;

public class HealthVitals : BaseEntity
{
    public Guid VisitId { get; set; }
    public Visit Visit { get; set; } = null!;

    public Guid ElderlyId { get; set; }

    public int? SystolicBp { get; set; } // mmHg
    public int? DiastolicBp { get; set; } // mmHg
    public decimal? BloodSugar { get; set; } // mg/dL
    public BloodSugarContext? BloodSugarContext { get; set; }
    public int? HeartRate { get; set; } // BPM
    public decimal? TemperatureCelsius { get; set; } // °C
    public int? SpO2 { get; set; } // %
    public decimal? WeightKg { get; set; } // kg
    public DateTimeOffset RecordedAt { get; set; }
}
