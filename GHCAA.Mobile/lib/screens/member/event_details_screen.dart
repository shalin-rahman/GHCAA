import '../../core/widgets/custom_network_image.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:image_picker/image_picker.dart';
import 'package:dio/dio.dart';
import '../../core/theme/app_theme.dart';
import '../../core/widgets/app_scaffold.dart';
import '../../core/widgets/glass_container.dart';
import '../../core/widgets/logo_spinner.dart';
import '../../core/widgets/confirm_dialog.dart';
import '../../core/api/api_client.dart';
import '../../core/utils/upload_file_naming.dart';
import '../../features/auth/auth_service.dart';
import '../../features/events/events_service.dart';
import '../../core/utils/app_utils.dart';
import '../../core/constants/app_constants.dart';
import '../../core/config/app_config.dart';
import '../../core/services/org_config_service.dart';

final eventDetailsProvider =
    FutureProvider.family<Map<String, dynamic>?, int>((ref, eventId) async {
  try {
    final dio = ref.read(dioProvider);
    final response = await dio.get('/events/$eventId');
    return response.data as Map<String, dynamic>;
  } catch (e) {
    // A null result renders as "Event not found." — without logging, a 500/403/timeout is
    // indistinguishable from a genuinely deleted event.
    debugPrint('eventDetailsProvider($eventId) failed: $e');
    return null;
  }
});

/// The member's newest registration for the event, or null when there is none (84.80).
/// Disposed with the screen, so a registration made elsewhere shows on the next open.
final myEventRegistrationProvider =
    FutureProvider.autoDispose.family<Map<String, dynamic>?, int>((ref, eventId) async {
  final rows = await ref.read(eventsServiceProvider).getMyRegistrations();
  for (final row in rows) {
    if (row['eventId'] == eventId) return row;
  }
  return null;
});

/// Shows the member's registration status, with a Cancel action while the API still allows one.
class MyRegistrationPanel extends ConsumerStatefulWidget {
  final Map<String, dynamic> registration;
  final String eventTitle;
  final bool requiresPayment;
  final VoidCallback onCancelled;

  const MyRegistrationPanel({
    super.key,
    required this.registration,
    required this.eventTitle,
    required this.requiresPayment,
    required this.onCancelled,
  });

  @override
  ConsumerState<MyRegistrationPanel> createState() => _MyRegistrationPanelState();
}

class _MyRegistrationPanelState extends ConsumerState<MyRegistrationPanel> {
  bool _busy = false;

  String get _status => widget.registration['status']?.toString() ?? '';

  Future<void> _cancel() async {
    final base = 'Cancel your registration for "${widget.eventTitle}"?';
    final confirmed = await showConfirmDialog(
      context,
      title: 'Cancel registration',
      message: widget.requiresPayment ? '$base ${EventCancelConstants.refundCaution}' : base,
      confirmLabel: 'Cancel registration',
      destructive: true,
    );
    if (!confirmed || !mounted) return;

    setState(() => _busy = true);
    final events = ref.read(eventsServiceProvider);
    final done = await events.cancelRegistration(widget.registration['id'] as int);
    if (!mounted) return;
    setState(() => _busy = false);
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(
      content: Text(done
          ? 'Registration cancelled.'
          : events.lastCancelError ?? 'Could not cancel the registration.'),
      backgroundColor: done ? null : Colors.redAccent,
    ));
    if (done) widget.onCancelled();
  }

  @override
  Widget build(BuildContext context) {
    final canCancel = EventCancelConstants.cancellableStatuses.contains(_status);
    return Row(
      children: [
        Expanded(
          child: Text('YOUR REGISTRATION: ${_status.toUpperCase()}',
              style: TextStyle(
                  color: canCancel ? AppTheme.royalGold : Colors.redAccent,
                  fontSize: 10,
                  fontWeight: FontWeight.w900,
                  letterSpacing: 1.5)),
        ),
        if (canCancel)
          TextButton(
            key: const ValueKey('cancel-registration'),
            onPressed: _busy ? null : _cancel,
            child: Text(_busy ? 'CANCELLING…' : 'CANCEL',
                style: const TextStyle(color: Colors.redAccent, fontWeight: FontWeight.w900)),
          ),
      ],
    );
  }
}

class EventDetailsScreen extends ConsumerWidget {
  final int eventId;

  const EventDetailsScreen({super.key, required this.eventId});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final detailsAsync = ref.watch(eventDetailsProvider(eventId));
    final roleAsync = ref.watch(roleProvider);
    final isAdmin = roleAsync.value?.isStaffAdminRole ?? false;
    final currency = ref.watch(orgCurrencyProvider);
    final dateFormat = ref.watch(orgDateFormatProvider);

    return AppScaffold(
      title: 'Event Details',
      breadcrumb: 'PORTAL > EVENTS',
      actions: isAdmin
          ? [
              IconButton(
                icon: const Icon(Icons.image_outlined,
                    color: Colors.white54, size: 20),
                tooltip: 'Upload Event Logo',
                onPressed: () => _uploadEventLogo(context, ref),
              ),
              IconButton(
                icon:
                    const Icon(Icons.edit, color: AppTheme.royalGold, size: 20),
                onPressed: () => detailsAsync.whenData((event) {
                  if (event != null) _showEditDialog(context, ref, event);
                }),
              ),
              IconButton(
                icon: const Icon(Icons.delete_outline,
                    color: Colors.redAccent, size: 20),
                onPressed: () => _confirmDelete(context, ref),
              ),
            ]
          : null,
      floatingActionButton: detailsAsync.maybeWhen(
        data: (event) {
          if (event == null) return null;
          if (event['requiresRegistration'] == false) return null;
          final isOpen = AppUtils.isEventRegistrationOpen(event);
          if (!isOpen && !isAdmin) {
            return null;
          }
          return FloatingActionButton.extended(
            onPressed: () => _showRegisterDialog(context, ref, event),
            backgroundColor: AppTheme.royalGold,
            icon: const Icon(Icons.how_to_reg, color: Colors.black, size: 20),
            label: const Text('REGISTER',
                style: TextStyle(
                    color: Colors.black,
                    fontWeight: FontWeight.w900,
                    fontSize: 10,
                    letterSpacing: 1.5)),
          );
        },
        orElse: () => null,
      ),
      child: detailsAsync.when(
        data: (event) {
          if (event == null) {
            return const Center(
                child: Text('Event not found.',
                    style: TextStyle(color: Colors.red)));
          }

          return SingleChildScrollView(
            padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 20),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                // Event Logo / Banner
                if (event['imageUrl'] != null &&
                    event['imageUrl'].toString().isNotEmpty)
                  ClipRRect(
                    borderRadius: BorderRadius.circular(16),
                    child: CustomNetworkImage(
                      imageUrl:
                          AppConfig.resolveImageUrl(event['imageUrl']) ?? '',
                      height: 180,
                      width: double.infinity,
                      fit: BoxFit.cover,
                      borderRadius: 0,
                      decodeSize: 600,
                      placeholderBuilder: (_) => const SizedBox(),
                      errorBuilder: (_) => const SizedBox(),
                    ),
                  ),
                if (event['imageUrl'] != null &&
                    event['imageUrl'].toString().isNotEmpty)
                  const SizedBox(height: 16),

                GlassContainer(
                    child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text((event['title'] ?? 'Global Event').toUpperCase(),
                        style: const TextStyle(
                            fontWeight: FontWeight.w900,
                            color: Colors.white,
                            fontSize: 18,
                            letterSpacing: 1)),
                    const SizedBox(height: 8),
                    Text(
                        'VENUE: ${event['location'] ?? event['venue'] ?? 'TBA'}',
                        style: const TextStyle(
                            color: AppTheme.royalGold,
                            fontSize: 10,
                            fontWeight: FontWeight.bold,
                            letterSpacing: 1.5)),
                    const Divider(color: Colors.white12, height: 32),
                    Text(event['description'] ?? 'No details available.',
                        style: const TextStyle(
                            color: Colors.white, fontSize: 14, height: 1.5)),
                    const SizedBox(height: 16),
                    _buildStatRow(
                      'Start Date',
                      AppUtils.formatDate(
                        event['startDate'] ?? event['eventDate'],
                        format: dateFormat.identifier,
                      ),
                    ),
                    // An informational-only event (requiresRegistration == false) has no
                    // registration/participation concept at all — the FAB is already hidden
                    // for it above; these rows must be hidden too, not just the button.
                    if (event['requiresRegistration'] != false) ...[
                      _buildStatRow('Participants',
                          '${event['participantCount'] ?? 0} listed'),
                      _buildStatRow(
                          'Entry Fee',
                          event['requiresPayment'] == false
                              ? 'FREE'
                              : AppUtils.formatCurrency(
                                  event['registrationFee'], currency)),
                    ],
                    _buildStatRow(
                        'Non-Members',
                        event['allowNonMembers'] == true
                            ? 'ALLOWED'
                            : 'MEMBERS ONLY'),
                    if (event['requiresRegistration'] != false)
                      ref.watch(myEventRegistrationProvider(eventId)).maybeWhen(
                            data: (reg) => reg == null
                                ? const SizedBox.shrink()
                                : Padding(
                                    padding: const EdgeInsets.only(top: 16),
                                    child: MyRegistrationPanel(
                                      registration: reg,
                                      eventTitle: event['title']?.toString() ?? 'this event',
                                      requiresPayment: event['requiresPayment'] == true,
                                      onCancelled: () {
                                        ref.invalidate(myEventRegistrationProvider(eventId));
                                        ref.invalidate(eventDetailsProvider(eventId));
                                      },
                                    ),
                                  ),
                            orElse: () => const SizedBox.shrink(),
                          ),
                    if (event['requiresRegistration'] != false) ...[
                      const SizedBox(height: 24),
                      const Text('REGISTERED MEMBERS',
                          style: TextStyle(
                              color: AppTheme.royalGold,
                              fontSize: 10,
                              fontWeight: FontWeight.w900,
                              letterSpacing: 1.5)),
                      const SizedBox(height: 12),
                      _buildAttendeeList(
                          event['registrations'] as List<dynamic>? ?? []),
                    ],
                  ],
                )),
              ],
            ),
          );
        },
        loading: () => const Center(child: LogoSpinner(size: 120)),
        error: (e, s) => Center(
            child: Text('Sync Error: $e',
                style: const TextStyle(color: Colors.red))),
      ),
    );
  }

  Widget _buildAttendeeList(List<dynamic> list) {
    if (list.isEmpty) {
      return const Text('No members registered yet.',
          style: TextStyle(color: Colors.white38, fontSize: 11));
    }

    return SizedBox(
      height: 50,
      child: ListView.builder(
        scrollDirection: Axis.horizontal,
        itemCount: list.length,
        itemBuilder: (ctx, idx) {
          final reg = list[idx];
          final m = reg['member'];
          if (m == null) return const SizedBox();

          final photo = AppConfig.resolveImageUrl(m['photoPath']);

          return Padding(
            padding: const EdgeInsets.only(right: 12),
            child: Tooltip(
              message: m['fullName'] ?? 'Alumnus',
              child: Container(
                decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    border: Border.all(
                        color: AppTheme.royalGold.withValues(alpha: 0.3),
                        width: 1)),
                child: CircleAvatar(
                  radius: 20,
                  backgroundColor: Colors.black26,
                  backgroundImage: photo != null
                      ? cachedImageProvider(ctx, photo, size: 40)
                      : null,
                  child: photo == null
                      ? Text(m['fullName']?[0] ?? '?',
                          style: const TextStyle(
                              fontSize: 10, color: AppTheme.royalGold))
                      : null,
                ),
              ),
            ),
          );
        },
      ),
    );
  }

  Widget _buildStatRow(String label, String val) {
    return Padding(
        padding: const EdgeInsets.only(bottom: 8.0),
        child: Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            Text(label.toUpperCase(),
                style: const TextStyle(
                    color: AppTheme.textSecondaryDark,
                    fontSize: 9,
                    fontWeight: FontWeight.w900,
                    letterSpacing: 1)),
            Text(val,
                style: const TextStyle(
                    color: Colors.white,
                    fontSize: 13,
                    fontWeight: FontWeight.bold)),
          ],
        ));
  }

  void _showEditDialog(
      BuildContext context, WidgetRef ref, Map<String, dynamic> event) {
    final titleCtrl = TextEditingController(text: event['title']);
    final descCtrl = TextEditingController(text: event['description']);
    bool saving = false;

    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppTheme.midnightSurface,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(24))),
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setStateModal) => Padding(
          padding: EdgeInsets.only(
              left: 24,
              right: 24,
              top: 24,
              bottom: MediaQuery.of(ctx).viewInsets.bottom + 32),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const Text('EDIT EVENT',
                  style: TextStyle(
                      color: AppTheme.royalGold,
                      fontWeight: FontWeight.w900,
                      letterSpacing: 2,
                      fontSize: 12)),
              const SizedBox(height: 20),
              TextField(
                controller: titleCtrl,
                style: const TextStyle(color: Colors.white),
                decoration: const InputDecoration(
                    labelText: 'Title',
                    labelStyle: TextStyle(color: AppTheme.royalGold),
                    enabledBorder: UnderlineInputBorder(
                        borderSide: BorderSide(color: Colors.white24))),
              ),
              const SizedBox(height: 16),
              TextField(
                controller: descCtrl,
                style: const TextStyle(color: Colors.white),
                maxLines: 3,
                decoration: const InputDecoration(
                    labelText: 'Description',
                    labelStyle: TextStyle(color: AppTheme.royalGold),
                    enabledBorder: UnderlineInputBorder(
                        borderSide: BorderSide(color: Colors.white24))),
              ),
              const SizedBox(height: 28),
              ElevatedButton(
                style: ElevatedButton.styleFrom(
                    backgroundColor: AppTheme.royalGold,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12))),
                onPressed: saving
                    ? null
                    : () async {
                        setStateModal(() => saving = true);
                        try {
                          final dio = ref.read(dioProvider);
                          await dio.put('/events/$eventId', data: {
                            'title': titleCtrl.text,
                            'description': descCtrl.text
                          });
                          ref.read(eventsServiceProvider).clearCache();
                          ref.invalidate(eventDetailsProvider(eventId));
                          if (ctx.mounted) Navigator.pop(ctx);
                          if (context.mounted) {
                            ScaffoldMessenger.of(context).showSnackBar(
                                const SnackBar(
                                    content:
                                        Text('Event updated successfully.')));
                          }
                        } catch (e) {
                          if (context.mounted) {
                            ScaffoldMessenger.of(context).showSnackBar(SnackBar(
                                content: Text('Update failed: $e'),
                                backgroundColor: Colors.redAccent));
                          }
                        } finally {
                          if (ctx.mounted) setStateModal(() => saving = false);
                        }
                      },
                child: saving
                    ? SizedBox(
                        height: 20, width: 20, child: LogoSpinner.small())
                    : const Text('SAVE CHANGES',
                        style: TextStyle(
                            color: Colors.black,
                            fontWeight: FontWeight.w900,
                            fontSize: 12,
                            letterSpacing: 1)),
              ),
            ],
          ),
        ),
      ),
    );
  }

  void _showRegisterDialog(
      BuildContext context, WidgetRef ref, Map<String, dynamic> event) {
    final requiresPayment = event['requiresPayment'] == true;
    final currency = ref.read(orgCurrencyProvider);
    final amountCtrl = TextEditingController();
    bool isSaving = false;

    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: AppTheme.midnightSurface,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(24))),
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setStateModal) => Padding(
          padding: EdgeInsets.only(
              left: 24,
              right: 24,
              top: 24,
              bottom: MediaQuery.of(ctx).viewInsets.bottom + 32),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text('REGISTER FOR ${event['title']?.toUpperCase()}',
                  style: const TextStyle(
                      color: AppTheme.royalGold,
                      fontWeight: FontWeight.w900,
                      letterSpacing: 2,
                      fontSize: 12)),
              const SizedBox(height: 20),
              if (requiresPayment) ...[
                Text(
                    'Custom Contribution (Minimum: ${currency.symbol}10 for free events if opted, or fixed fee)',
                    style: const TextStyle(
                        color: AppTheme.textSecondaryDark, fontSize: 10)),
                const SizedBox(height: 8),
                TextField(
                  controller: amountCtrl,
                  keyboardType: TextInputType.number,
                  style: const TextStyle(color: Colors.white),
                  decoration: InputDecoration(
                      labelText: 'Amount (${currency.symbol})',
                      labelStyle: const TextStyle(color: AppTheme.royalGold),
                      enabledBorder: const UnderlineInputBorder(
                          borderSide: BorderSide(color: Colors.white24))),
                ),
                const SizedBox(height: 16),
              ] else ...[
                const Text('This is a free event. No payment is required.',
                    style: TextStyle(
                        color: AppTheme.textSecondaryDark, fontSize: 12)),
                const SizedBox(height: 16),
              ],
              const SizedBox(height: 28),
              ElevatedButton(
                style: ElevatedButton.styleFrom(
                    backgroundColor: AppTheme.royalGold,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12))),
                onPressed: isSaving
                    ? null
                    : () async {
                        // Mobile Validation Replica
                        if (requiresPayment) {
                          final val = double.tryParse(amountCtrl.text) ?? 0;
                          final fee = event['registrationFee'] ?? 0;
                          if (fee == 0 && val < 10 && val > 0) {
                            ScaffoldMessenger.of(context).showSnackBar(SnackBar(
                                content: Text(
                                    'Contribution must be at least ${currency.symbol}10 (${currency.code}) if provided.'),
                                backgroundColor: Colors.orangeAccent));
                            return;
                          }
                        }

                        setStateModal(() => isSaving = true);
                        try {
                          // registerForEvent logs-and-returns false on failure rather than throwing
                          // (a duplicate registration, a closed event, an expired session) — the result
                          // must be checked, or a failed registration reports "successful" to the member.
                          final events = ref.read(eventsServiceProvider);
                          final success = await events
                              .registerForEvent(eventId,
                                  amount: requiresPayment
                                      ? double.tryParse(amountCtrl.text)
                                      : null,
                                  paymentRef:
                                      'APP-REG-${DateTime.now().millisecondsSinceEpoch.toString().substring(5)}');
                          if (!success) {
                            if (context.mounted) {
                              ScaffoldMessenger.of(context)
                                  .showSnackBar(SnackBar(
                                content: Text(events.lastRegisterError ??
                                    'Registration failed. It may already be registered, closed, or your session expired.'),
                                backgroundColor: Colors.redAccent,
                              ));
                            }
                            return;
                          }
                          if (ctx.mounted) Navigator.pop(ctx);
                          if (context.mounted) {
                            ScaffoldMessenger.of(context).showSnackBar(
                                const SnackBar(
                                    content: Text('Registration successful.')));
                            context.pop(); // Go back from details
                          }
                        } catch (e) {
                          if (context.mounted) {
                            ScaffoldMessenger.of(context).showSnackBar(SnackBar(
                                content: Text('Registration failed: $e'),
                                backgroundColor: Colors.redAccent));
                          }
                        } finally {
                          if (ctx.mounted) {
                            setStateModal(() => isSaving = false);
                          }
                        }
                      },
                child: isSaving
                    ? SizedBox(
                        height: 20, width: 20, child: LogoSpinner.small())
                    : const Text('CONFIRM REGISTRATION',
                        style: TextStyle(
                            color: Colors.black,
                            fontWeight: FontWeight.w900,
                            fontSize: 12,
                            letterSpacing: 1)),
              ),
            ],
          ),
        ),
      ),
    );
  }

  void _uploadEventLogo(BuildContext context, WidgetRef ref) async {
    final picker = ImagePicker();
    final file =
        await picker.pickImage(source: ImageSource.gallery, imageQuality: 85);
    if (file == null) return;

    try {
      final dio = ref.read(dioProvider);
      final formData = FormData.fromMap({
        'logo': await MultipartFile.fromFile(file.path,
            filename: UploadFileNaming.forType('newsimage', file.path)),
      });
      final response =
          await dio.post('/events/admin/$eventId/logo', data: formData);
      if (response.statusCode == 200) {
        ref.read(eventsServiceProvider).clearCache();
        ref.invalidate(eventDetailsProvider(eventId));
        if (context.mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
              const SnackBar(content: Text('Event logo updated.')));
        }
      }
    } catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text('Upload failed: $e'),
            backgroundColor: Colors.redAccent));
      }
    }
  }

  Future<void> _confirmDelete(BuildContext context, WidgetRef ref) async {
    final confirm = await showConfirmDialog(
      context,
      title: 'Delete Event',
      message:
          'Are you sure you want to delete this event? This action cannot be undone.',
      confirmLabel: 'Delete',
      destructive: true,
    );
    if (!confirm || !context.mounted) return;

    try {
      final dio = ref.read(dioProvider);
      await dio.delete('/events/$eventId');
      ref.read(eventsServiceProvider).clearCache();
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Event deleted successfully.')));
        context.pop();
      }
    } catch (e) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text('Delete failed: $e'),
            backgroundColor: Colors.redAccent));
      }
    }
  }
}
