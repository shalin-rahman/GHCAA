using GHCAA.Application.DTOs;

namespace GHCAA.Application.Interfaces
{
    /// <summary>
    /// Read-only access to the institution profile pack chosen by ORG_PROFILE.
    /// </summary>
    public interface IInstitutionProfileProvider
    {
        string ProfileName { get; }

        /// <summary>Returns a new copy on each call, so callers can't change what others see.</summary>
        OrgConfigDto GetOrgConfig();

        /// <summary>
        /// Full path of a pack file, taken from the active profile or else from the default profile.
        /// Null when neither has it.
        /// </summary>
        string? ResolvePath(string relativePath);
    }
}
