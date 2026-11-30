namespace ClinicSpace.Api.Domain;
public class Region
{
    public int RegionId { get; set; }
    public required string Name { get; set; }
    public List<Site> Sites { get; set; } = [];
}