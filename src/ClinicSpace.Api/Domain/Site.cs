namespace ClinicSpace.Api.Domain;

public class Site
{
    public int SiteId { get; set; }
    public int RegionId { get; set; }
    public required string Name { get; set; }
    public Region Region { get; set; } = null!;
    public List<Building> Buildings { get; set; } = [];
}
