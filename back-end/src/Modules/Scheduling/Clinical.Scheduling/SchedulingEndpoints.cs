using Clinical.Scheduling.Appointments;
using Clinical.Scheduling.Availability;
using Clinical.Scheduling.Clinicians;
using Clinical.Scheduling.Hours;
using Clinical.Scheduling.Policy;
using Clinical.Scheduling.SelfService;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Scheduling;

public static class SchedulingEndpoints
{
    public static IEndpointRouteBuilder MapSchedulingEndpoints(this IEndpointRouteBuilder routes) =>
        routes
            .MapSchedulingHoursEndpoints()
            .MapSchedulingAvailabilityEndpoints()
            .MapSchedulingAppointmentEndpoints()
            .MapSchedulingClinicianEndpoints()
            .MapSchedulingPolicyEndpoints()
            .MapSchedulingSelfEndpoints();
}
