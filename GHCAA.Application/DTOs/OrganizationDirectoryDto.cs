namespace GHCAA.Application.DTOs
{
    // One employer named in members' current professional records, with the members who work there.
    public class OrganizationDirectoryDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Sector { get; set; }
        public string? Location { get; set; }
        public List<OrganizationMemberDto> Members { get; set; } = new();
    }

    public class OrganizationMemberDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? MembershipNumber { get; set; }
        public string? Designation { get; set; }
        public string? PhotoPath { get; set; }
    }
}
