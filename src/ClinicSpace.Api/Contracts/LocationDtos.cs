namespace ClinicSpace.Api.Contracts;

// What the API returns for locations. Separate from the entities so the JSON contract does not change
// when a table does, and so the entities' two-way links (Region <-> Site) can never loop in the output.
public sealed record BuildingDto(int Id, string Name);

public sealed record SiteDto(int Id, string Name, List<BuildingDto> Buildings);

public sealed record RegionDto(int Id, string Name, List<SiteDto> Sites);
