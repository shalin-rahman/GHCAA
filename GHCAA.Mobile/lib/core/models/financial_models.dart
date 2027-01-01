import '../utils/app_utils.dart';
/// Typed shape for GET /financials/my-history (PaymentHistory) and
/// GET /financials/my-dues (MembershipDue). Required fields mirror GHCAA.Domain's
/// non-nullable columns (Amount, PaidAt, IsPaid) — a missing one means the API
/// contract drifted, not a legitimately empty value, so this throws rather than
/// silently defaulting to 0/false the way the old raw-map reads did.
class LedgerEntry {
  final double amount;
  final DateTime paidAt;
  final String financialCategory;
  final String? notes;
  final String? status;

  // Set by the API only when an admin rejected the payment, never for a gateway failure.
  final String? rejectionReason;
  final Map<String, dynamic> raw;

  LedgerEntry({
    required this.amount,
    required this.paidAt,
    required this.financialCategory,
    this.notes,
    this.status,
    this.rejectionReason,
    required this.raw,
  });

  factory LedgerEntry.fromJson(Map<String, dynamic> json) {
    return LedgerEntry(
      amount: (json['amount'] as num).toDouble(),
      paidAt: AppUtils.parseUtc(json['paidAt'] as String)!,
      financialCategory: json['financialCategory'] as String,
      notes: json['notes'] as String?,
      status: json['status']?.toString(),
      rejectionReason: _nonBlank(json['rejectionReason'] as String?),
      raw: json,
    );
  }

  static String? _nonBlank(String? s) => (s == null || s.trim().isEmpty) ? null : s.trim();

  // Status arrives as the PaymentStatus name or its number (Completed 1, Failed 2, Refunded 3).
  bool _isStatus(String name, String number) =>
      status?.toLowerCase() == name.toLowerCase() || status == number;

  bool get isFailed => _isStatus('Failed', '2');

  // A refunded payment was paid first, so it keeps its receipt.
  bool get hasReceipt => _isStatus('Completed', '1') || _isStatus('Refunded', '3');
}

class DueItem {
  final double amount;
  final bool isPaid;
  final Map<String, dynamic> raw;

  DueItem({
    required this.amount,
    required this.isPaid,
    required this.raw,
  });

  factory DueItem.fromJson(Map<String, dynamic> json) {
    return DueItem(
      amount: (json['amount'] as num).toDouble(),
      isPaid: json['isPaid'] as bool,
      raw: json,
    );
  }
}
