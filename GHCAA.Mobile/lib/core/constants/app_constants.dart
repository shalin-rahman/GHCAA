import '../theme/app_theme.dart';

class AppConstants {
  // Spacing & Padding - Linked to AppTheme 8pt Grid
  static const double paddingSmall = AppTheme.spaceS;      // 8.0
  static const double paddingMedium = AppTheme.spaceM;     // 16.0
  static const double paddingLarge = AppTheme.spaceL;      // 24.0
  static const double paddingExtraLarge = AppTheme.spaceXL; // 32.0

  // BorderRadius - Linked to AppTheme
  static const double radiusSmall = AppTheme.radiusS;      // 8.0
  static const double radiusMedium = AppTheme.radiusM;     // 12.0
  static const double radiusLarge = AppTheme.radiusL;      // 16.0
  static const double radiusExtraLarge = AppTheme.radiusXL; // 24.0

  // Animations
  static const Duration durationFast = Duration(milliseconds: 200);
  static const Duration durationMedium = Duration(milliseconds: 400);
  static const Duration durationSlow = Duration(milliseconds: 600);

  // Layout
  static const double idCardAspectRatio = 0.63;
}

// 95.3: values match the API's VacancyReason enum, sent as strings.
class GovernanceConstants {
  static const List<Map<String, String>> vacancyReasonOptions = [
    {'value': 'Died', 'label': 'Died'},
    {'value': 'Resigned', 'label': 'Resigned'},
    {'value': 'Removed', 'label': 'Removed'},
    {'value': 'TermEnded', 'label': 'Term ended'},
    {'value': 'Other', 'label': 'Other'},
  ];
  static const String vacancyReasonOther = 'Other';
  // Same limit as Constants.Governance.VacancyNoteMaxLength on the API.
  static const int vacancyNoteMaxLength = 500;

  // 37.14m: values match the API's HandoverCheckItem enum, in the same order as the web list.
  static const List<Map<String, String>> handoverCheckItems = [
    {'value': 'Constitution', 'label': 'Constitution'},
    {'value': 'MinuteBooks', 'label': 'Minute books'},
    {'value': 'MembershipRegister', 'label': 'Membership register'},
    {'value': 'BankDocuments', 'label': 'Bank documents'},
    {'value': 'ChequeBooks', 'label': 'Cheque books'},
    {'value': 'FinancialRecords', 'label': 'Financial records'},
    {'value': 'FixedAssets', 'label': 'Fixed assets'},
    {'value': 'OfficeKeys', 'label': 'Office keys'},
    {'value': 'WebsiteAccess', 'label': 'Website access'},
    {'value': 'EmailAccounts', 'label': 'Email accounts'},
    {'value': 'SocialMediaAccounts', 'label': 'Social media accounts'},
    {'value': 'DigitalArchive', 'label': 'Digital archive'},
    {'value': 'ElectionArchive', 'label': 'Election archive'},
    {'value': 'Contracts', 'label': 'Contracts'},
    {'value': 'OfficialSeal', 'label': 'Official seal'},
  ];
}

// Phase names as the API sends them (ElectionPhase in GHCAA.Domain.Enums).
class ElectionPhases {
  static const String announced = 'Announced';
  static const String nomination = 'Nomination';
  static const String scrutiny = 'Scrutiny';
  static const String withdrawal = 'Withdrawal';
  static const String candidateList = 'CandidateList';
  static const String campaign = 'Campaign';
  static const String polling = 'Polling';
  static const String counting = 'Counting';
  static const String declared = 'Declared';
  static const String archived = 'Archived';
}

// Same limits as the API and the web admin (app.constants.ts ELECTION_RULES_UNLOCK).
class ElectionConstants {
  static const String superAdminRole = 'SuperAdmin';
  // The ElectionStaff policy on the API. Same list as ELECTION_STAFF_ROLES on the web.
  static const List<String> electionStaffRoles = [
    superAdminRole, 'Admin', 'ElectionOfficial',
  ];
  // The AdminOnly policy on the API. Same list as ADMIN_ROLES on the web.
  static const List<String> adminRoles = [superAdminRole, 'Admin'];
  static const int unlockDefaultMinutes = 30;
  static const int unlockMaxMinutes = 60;
  static const int unlockReasonMin = 20;
  static const int unlockReasonMax = 1000;
  static const int appointmentReasonMax = 400;

  // Help lines under the election fields. Same wording as app.constants.ts
  // (API_ENDPOINTS.ADMIN_ELECTIONS and ELECTION_RULES_UNLOCK).
  static const String nominationOpensHint =
      'First day nominations can be sent in.';
  static const String nominationClosesHint =
      'Last day nominations can be sent in. It must not be before the day they open.';
  static const String scrutinyHint =
      'Optional. The day nominations are checked. It must fall after nominations close and before polling opens.';
  static const String withdrawalClosesHint =
      'Optional. The last day a candidate can withdraw. It must fall after nominations close and before polling opens.';
  static const String pollingOpensHint =
      'First day members can vote. Voting cannot open until the returning officer key is set.';
  static const String pollingClosesHint =
      'Last day members can vote. The governance period must start on or after this day, unless this is a test run.';
  static const String testRunHint =
      'Hidden from members and the public. Puts nobody on the committee.';
  static const String unfreezeReasonHint =
      'Unfreezing deletes the frozen voter roll so it can be frozen again. It is refused once a nomination is in or the cutoff before nominations close has passed. The reason is logged.';
  static const String unlockWhatHint =
      'While an unlock is open, frozen election rules can be changed and every change is logged with the reason. It closes by itself when the time is up, or sooner with Close now, and the rules lock again. Revoking an appointment stays locked.';
  static const String unlockReasonHint =
      'Say what went wrong. It is logged and shown while the unlock is open.';
  static const String unlockMinutesHint =
      'How long the unlock stays open. The default is $unlockDefaultMinutes minutes and the most is $unlockMaxMinutes. It is short on purpose, so the rules are not left open by mistake.';

  // 37.14m. Form records sheet. Same wording as ADMIN_ELECTIONS in app.constants.ts.
  static const String formRecordsTitle = 'Form records';
  static const String finalListOnLabel = 'Final candidate list published';
  static const String campaignOpensOnLabel = 'Campaign opens';
  static const String campaignClosesOnLabel = 'Campaign closes';
  static const String silenceStartsAtLabel = 'Campaign silence starts';
  static const String venueLabel = 'Polling venue';
  static const String noticeReferenceLabel = 'Notice reference';
  static const String recountWindowEndsOnLabel = 'Recount requests close';
  static const String formDetailsHint =
      'Shown on the printed notices. A field left empty is cleared and the form prints a blank line.';
  static const String formDetailsSaved = 'Form details saved.';
  static const String consentLabel = 'Consent signed';
  static const String consentSaved = 'Consent time saved.';
  static const String consentMissing = 'No consent recorded';
  static const String scrutinyChecksTitle = 'Scrutiny checklist';
  static const Map<String, String> scrutinyRefusals = {
    'consent-missing': 'The nominee has not recorded consent yet.',
    'founding-check-missing':
        'This position is reserved for Founding Members. Tick the Founding member item on the checklist if the rule is met.',
  };
  static const String recountsTitle = 'Recount requests';
  static const String recountsEmpty = 'No recount requests.';
  static const String recountSeatLabel = 'Position';
  static const String recountApplicantLabel = 'Applicant name';
  static const String recountApplicantMemberLabel = 'Applicant member ID';

  // 37.16i. Same wording as ADMIN_ELECTIONS in app.constants.ts.
  static const String printRecordsTitle = 'Print records';
  static const String printRecordsEmpty = 'No filled forms have been printed yet.';
  static const String printRecordsWebOnly = 'Revoke a print on the web portal.';
  static const String printRecordsLoadFailed = 'Could not load the print records.';
  static const String recountGroundsLabel = 'Grounds';
  static const String recountExplanationLabel = 'Explanation';
  static const String recountReceivedAtLabel = 'Received';
  static const String recountRecorded = 'Recount request recorded.';
  static const String recountRefuseReasonLabel = 'Reason';
  static const String recountRefuseReasonRequired =
      'Give a reason when refusing a recount.';
  static const String recountDecided = 'Decision recorded.';
  static const String recountPending = 'Waiting for a decision';
  static const String recountAllowed = 'Allowed';
  static const String recountRefused = 'Refused';
  static const String recountFiguresTitle = 'Recount figures';
  static const String recountFiguresSaved = 'Recount figures saved.';
  static const String recountNoResult =
      'This position has no declared result to recount.';

  // 37.14a. Key holders. Same wording as ADMIN_ELECTIONS in app.constants.ts.
  static const String keyHoldersTitle = 'Key copy holders';
  static String keyHoldersHint(int count) =>
      'Choose $count officials to keep a copy of the key file. Each one confirms it has their copy before polling can open.';
  static const String keyHoldersTooFew =
      'There are not enough accepted officials yet. Appoint them and have them accept first.';
  static const String keyCopiesTitle = 'Key copies';
  static const String keyCopyConfirmButton = 'Confirm my copy';
  static const String keyCopyConfirmTitle = 'Confirm your key copy';
  static const String keyCopyConfirmMessage =
      'Confirm only if you have the key file and it is stored safely. This goes in the audit log and cannot be undone.';
  static const String keyCopyConfirmed = 'Recorded in the audit log.';

  // ScrutinyCheckItem on the API, in enum order.
  static const List<Map<String, String>> scrutinyCheckItems = [
    {'value': 'MembershipVerified', 'label': 'Membership verified'},
    {'value': 'VotingMember', 'label': 'Is a voting member'},
    {
      'value': 'MinimumMembershipPeriod',
      'label': 'Minimum membership period met'
    },
    {
      'value': 'FoundingMemberRequirement',
      'label': 'Founding member rule met, where the seat needs it'
    },
    {'value': 'DocumentsComplete', 'label': 'Documents complete'},
    {'value': 'NominationFeePaid', 'label': 'Nomination fee paid'},
    {'value': 'DeclarationSigned', 'label': 'Declaration signed'},
  ];
}

// 84.80: same text as Constants.EventCancellation.RefundCaution on the API.
class EventCancelConstants {
  static const String refundCaution =
      'Any refund depends on approval by the authority. If the refund is not approved, the amount will not be returned.';
  // Rejected and Cancelled rows answer 409, so they get no Cancel action.
  static const List<String> cancellableStatuses = ['Pending', 'Approved', 'Waitlisted'];
}

// 98.18: how long lookups, events and jobs stay cached in memory.
class CacheConstants {
  static const Duration listCacheTtl = Duration(minutes: 5);
}

// 98.17: page size for the events, jobs and gallery lists. Matches the web client.
class PagingConstants {
  static const int listPageSize = 20;
}

// 98.19: share of traces sent to Sentry.
class ObservabilityConstants {
  static const double releaseTracesSampleRate = 0.1;
  static const double debugTracesSampleRate = 1.0;
}

// 98.16: decode size uses the device pixel ratio up to this cap, so a 4x screen
// does not decode a thumbnail at 4x.
class ImageConstants {
  static const double maxDecodePixelRatio = 3.0;
}
