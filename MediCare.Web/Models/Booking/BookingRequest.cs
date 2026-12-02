using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MediCare.Data.Models.Enums;

namespace MediCare.Web.Models.Booking;

/// <summary>JSON sent by the booking page when the patient presses "Request appointment".</summary>
public class BookingRequest
{
    [Required] public int DoctorId { get; set; }

    [Required] public DateTime Date { get; set; }

    /// <summary>"HH:mm" of the chosen slot.</summary>
    [Required] public TimeSpan StartTime { get; set; }

    /// <summary>"Clinic" / "Video" / "FollowUp" (sent as text by the page).</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public AppointmentType Type { get; set; } = AppointmentType.Clinic;

    [StringLength(500)] public string? Reason { get; set; }

    public bool RemindBySms { get; set; }
    public bool RemindByEmail { get; set; }

    /// <summary>When set, this request moves that appointment instead of creating a new one.</summary>
    public int? RescheduleAppointmentId { get; set; }
}
