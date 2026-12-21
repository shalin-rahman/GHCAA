export interface SocialLinks {
  facebook?: string;
  whatsapp?: string;
  youtube?: string;
  linkedin?: string;
  instagram?: string;
}

export interface OrgBranding {
  appName: string;
  shortName: string;
  fullName: string;
  memberNickname: string;
  institutionName: string;
  institutionAcronym: string;
  membershipNumberPrefix: string;
  transactionPrefix: string;
  approvalSeal: string;
  /** Founding date as printed on letterhead — Constitution, Article I. */
  establishedOn: string;
  logoUrl: string;
  /** Governing-document PDF that predates the versioned Constitution table — see constitution.ts. */
  constitutionPdfUrl: string;
  primaryColor: string;
  accentColor: string;
}

export interface OrgContact {
  supportEmail: string;
  importEmailBase: string;
  emailDomain: string;
  registeredOffice: string;
  campusAddress: string;
  phoneNumbers: string[];
  mapEmbedUrl: string;
  portalBaseUrl: string;
  socialLinks: SocialLinks;
}

export interface OrgCurrency {
  code: string;
  symbol: string;
  name: string;
}

export interface FeatureToggles {
  enableEvents: boolean;
  enableJobHub: boolean;
  enableGallery: boolean;
  enableForum: boolean;
  enableMentorship: boolean;
  enableFamilyLink: boolean;
  enableMagazine: boolean;
  enablePolls: boolean;
  enableGamification: boolean;
  enablePublicDirectory: boolean;
  enableDigitalIdCard: boolean;
  enableCertificates: boolean;
  enableSocialAuth: boolean;
  requirePaymentForMembership: boolean;
  requireDocumentUpload: boolean;
  allowSelfRegistration: boolean;
  allowNonMemberEventRegistration: boolean;
  enableFundraising: boolean;
  enableScholarships: boolean;
  enableLegacyArchive: boolean;
  enablePublicOrganizations: boolean;
}

export interface OrgWorkflow {
  memberApprovalMode: string;
  otpVerificationRequired: boolean;
  defaultMembershipType: string;
  adminEmailOnNewRegistration: boolean;
  /** 'Sms' | 'Email' | 'Both' — which channel member alerts go out on. */
  notificationChannel: string;
  /** 'Gmail' | 'Brevo'. Null or absent means the server's EmailSettings:Provider. */
  emailProvider?: string | null;
  /** News image uploads one account may make per UTC day. Below 1 means no limit. */
  newsImageUploadsPerDay: number;
  /** Months a new ID card or certificate stays valid. 0 means it never expires. */
  credentialValidityMonths: number;
}

export interface NavLabels {
  administration: string;
  myAccount: string;
  community: string;
  mediaAndTools: string;
  adminRoleLabel: string;
  memberRoleLabel: string;
  batchPrefix: string;
}

export interface LocalePack {
  orgName: string;
  tagline: string;
  memberLabel: string;
  memberPluralLabel: string;
  memberNickname: string;
  alumniLabel: string;
  membershipLabel: string;
  membershipTypeLabels: Record<string, string>;
  memberCategoryLabels: Record<string, string>;
  nav: NavLabels;
}

export interface OrgLocalization {
  dateFormat?: import('../constants/app.constants').DateFormat;
  locales: Record<string, LocalePack>;
}

export interface OrgConfig {
  orgId: string;
  schemaVersion: number;
  branding: OrgBranding;
  contact: OrgContact;
  currency: OrgCurrency;
  enabledGatewayMethods?: string[];
  features: FeatureToggles;
  workflow: OrgWorkflow;
  localization: OrgLocalization;
  documents?: DocumentEntry[];
  elections?: import('./election.models').ElectionSettings;
}

export interface DocumentEntry {
  label: string;
  url: string;
  version: string;
  group: string;
}
