namespace ClinicSpace.Api.Domain;

public class RequestStatus
{
    public RequestStatusType StatusId { get; set; }
    public required string Name { get; set; }
}
