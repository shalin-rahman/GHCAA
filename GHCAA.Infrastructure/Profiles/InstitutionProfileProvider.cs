using System.Text.Json;
using System.Text.RegularExpressions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;

namespace GHCAA.Infrastructure.Profiles
{
    // Kept out of the Services namespace so the scan in DependencyInjection doesn't register it as scoped.
    public partial class InstitutionProfileProvider : IInstitutionProfileProvider
    {
        public const string DefaultProfileName = "default";
        private const string OrgConfigFile = "org-config.json";

        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        private static readonly string[] RequiredKeys =
        [
            "orgId", "schemaVersion",
            "branding.shortName", "branding.fullName", "branding.memberNickname",
            "branding.institutionName", "branding.institutionAcronym",
            "branding.membershipNumberPrefix", "branding.approvalSeal", "branding.logoUrl",
            "branding.primaryColor", "branding.accentColor",
            "contact.supportEmail", "contact.importEmailBase", "contact.portalBaseUrl",
            "currency.code", "currency.symbol", "currency.name",
            "workflow.memberApprovalMode", "workflow.defaultMembershipType", "workflow.membershipTypes",
            "localization.defaultLocale", "localization.supportedLocales"
        ];

        // Checked once per entry in localization.supportedLocales.
        private static readonly string[] RequiredLocaleKeys =
        [
            "orgName", "memberLabel", "memberPluralLabel", "alumniLabel", "membershipLabel",
            "membershipTypeLabels", "memberCategoryLabels", "ecRoleLabels", "nav", "emailSubjects"
        ];

        private readonly string _profileDir;
        private readonly string _defaultDir;
        private readonly string _orgConfigJson;

        public string ProfileName { get; }

        public InstitutionProfileProvider(string profilesRoot, string? profileName)
        {
            ProfileName = string.IsNullOrWhiteSpace(profileName) ? DefaultProfileName : profileName.Trim();

            // The name becomes a folder, so path separators and dots are not allowed.
            if (!ProfileNamePattern().IsMatch(ProfileName))
                throw new InvalidOperationException(
                    $"ORG_PROFILE '{ProfileName}' is not valid. Use letters, digits, '-' or '_'.");

            _profileDir = Path.GetFullPath(Path.Combine(profilesRoot, ProfileName));
            _defaultDir = Path.GetFullPath(Path.Combine(profilesRoot, DefaultProfileName));

            // A mistyped name would otherwise run silently on the default pack.
            if (!Directory.Exists(_profileDir))
                throw new InvalidOperationException($"Institution profile folder not found: {_profileDir}");

            var orgConfigPath = ResolvePath(OrgConfigFile)
                ?? throw new InvalidOperationException(
                    $"Institution profile '{ProfileName}' has no {OrgConfigFile}, and neither does the default profile.");

            _orgConfigJson = File.ReadAllText(orgConfigPath);
            Validate(_orgConfigJson, orgConfigPath);
        }

        public OrgConfigDto GetOrgConfig() => JsonSerializer.Deserialize<OrgConfigDto>(_orgConfigJson, JsonOpts)!;

        public string? ResolvePath(string relativePath)
        {
            foreach (var dir in new[] { _profileDir, _defaultDir })
            {
                var path = Path.GetFullPath(Path.Combine(dir, relativePath));
                if (path.StartsWith(dir + Path.DirectorySeparatorChar) && File.Exists(path))
                    return path;
            }

            return null;
        }

        // Checks the raw JSON because OrgConfigDto fills absent keys with its own defaults.
        private static void Validate(string json, string path)
        {
            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Invalid JSON in {path}: {ex.Message}", ex);
            }

            using (document)
            {
                var root = document.RootElement;
                var missing = RequiredKeys.Where(key => !HasValue(root, key)).ToList();

                if (TryFind(root, "localization.supportedLocales", out var locales) && locales.ValueKind == JsonValueKind.Array)
                {
                    foreach (var locale in locales.EnumerateArray())
                    {
                        missing.AddRange(RequiredLocaleKeys
                            .Select(key => $"localization.locales.{locale.GetString()}.{key}")
                            .Where(key => !HasValue(root, key)));
                    }
                }

                if (missing.Count > 0)
                    throw new InvalidOperationException(
                        $"{path} is missing required keys: {string.Join(", ", missing)}");
            }

            try
            {
                JsonSerializer.Deserialize<OrgConfigDto>(json, JsonOpts);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Wrong value type in {path}: {ex.Message}", ex);
            }
        }

        private static bool HasValue(JsonElement root, string dottedKey) =>
            TryFind(root, dottedKey, out var value) && value.ValueKind switch
            {
                JsonValueKind.Null => false,
                JsonValueKind.String => !string.IsNullOrWhiteSpace(value.GetString()),
                JsonValueKind.Array => value.GetArrayLength() > 0,
                JsonValueKind.Object => value.EnumerateObject().Any(),
                _ => true
            };

        private static bool TryFind(JsonElement root, string dottedKey, out JsonElement value)
        {
            value = root;
            foreach (var part in dottedKey.Split('.'))
            {
                if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(part, out value))
                    return false;
            }

            return true;
        }

        [GeneratedRegex("^[A-Za-z0-9_-]+$")]
        private static partial Regex ProfileNamePattern();
    }
}
