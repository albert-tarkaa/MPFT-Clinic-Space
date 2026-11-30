namespace ClinicSpace.Api.Domain;

public class Building
{
    public int BuildingId { get; set; }
    public int SiteId { get; set; }
    public required string Name { get; set; }
    public Site Site { get; set; } = null!;
}
