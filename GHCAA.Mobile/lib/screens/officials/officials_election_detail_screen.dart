import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/constants/app_constants.dart';
import '../../core/theme/app_theme.dart';
import '../../core/utils/app_utils.dart';
import '../../core/widgets/confirm_dialog.dart';
import '../../core/widgets/app_scaffold.dart';
import '../../core/widgets/empty_state_widget.dart';
import '../../core/widgets/glass_container.dart';
import '../../core/widgets/logo_spinner.dart';
import '../../features/elections/election_service.dart';
import 'officials_dashboard_screen.dart';

final officialsAppointmentsProvider = FutureProvider.autoDispose
    .family<List<ElectionAppointment>, int>((ref, id) async {
  return ref.read(electionServiceProvider).getAppointments(id);
});

final officialsNominationsProvider =
    FutureProvider.autoDispose.family<List<Nomination>, int>((ref, id) async {
  return ref.read(electionServiceProvider).getNominations(id);
});

final officialsKeyCopiesProvider = FutureProvider.autoDispose
    .family<List<ElectionKeyCopy>, int>((ref, id) async {
  return ref.read(electionServiceProvider).getKeyCopies(id);
});

// One election for an official. Each section needs its own permission, as on
// the web officials area. The only action here is confirming your own key copy;
// the rest stay on the web console.
class OfficialsElectionDetailScreen extends ConsumerWidget {
  final int electionId;
  const OfficialsElectionDetailScreen({super.key, required this.electionId});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final electionsAsync = ref.watch(officialsElectionsProvider);

    return AppScaffold(
      title: 'Election',
      breadcrumb: 'OFFICIALS > ELECTION',
      child: electionsAsync.when(
        loading: () => const Center(child: LogoSpinner(size: 120)),
        error: (e, s) => const EmptyStateWidget(
            'The election is unavailable. Try again later.',
            icon: Icons.error_outline),
        data: (list) {
          final matches = list.where((e) => e.id == electionId);
          if (matches.isEmpty) {
            return const EmptyStateWidget('This election is not open to you.',
                icon: Icons.lock_outline);
          }
          return _Detail(election: matches.first);
        },
      ),
    );
  }
}

class _Detail extends ConsumerWidget {
  final AdminElection election;
  const _Detail({required this.election});

  bool _can(String permission) => election.myPermissions.contains(permission);

  String _copyLine(ElectionKeyCopy c) {
    final state = c.destroyedAt != null
        ? 'Destroyed ${AppUtils.formatDate(c.destroyedAt)}'
        : c.confirmedAt != null
            ? 'Confirmed ${AppUtils.formatDate(c.confirmedAt)}'
            : 'Not confirmed yet';
    return '${c.holderName}. Recorded ${AppUtils.formatDate(c.recordedAt)}. $state.';
  }

  // The step-up interceptor asks for a code and replays the call.
  Future<void> _confirmCopy(BuildContext context, WidgetRef ref) async {
    final confirmed = await showConfirmDialog(
      context,
      title: ElectionConstants.keyCopyConfirmTitle,
      message: ElectionConstants.keyCopyConfirmMessage,
      confirmLabel: ElectionConstants.keyCopyConfirmButton,
    );
    if (!confirmed || !context.mounted) return;
    final messenger = ScaffoldMessenger.of(context);
    String said = ElectionConstants.keyCopyConfirmed;
    try {
      await ref.read(electionServiceProvider).confirmKeyCopy(election.id);
    } on DioException catch (e) {
      said = 'Could not record it: ${e.message ?? e}';
    }
    // Reload either way, a 409 means the list on screen is out of date.
    if (context.mounted) ref.invalidate(officialsKeyCopiesProvider(election.id));
    messenger.showSnackBar(SnackBar(content: Text(said)));
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final text = Theme.of(context).textTheme;
    final nominations = _can('DecideNominations')
        ? ref.watch(officialsNominationsProvider(election.id)).value
        : null;
    final appointments = _can('ViewDashboard')
        ? ref.watch(officialsAppointmentsProvider(election.id)).value
        : null;
    final copies = ref.watch(officialsKeyCopiesProvider(election.id)).value;

    return ListView(
      padding: const EdgeInsets.all(AppTheme.spaceM),
      children: [
        GlassContainer(
          padding: const EdgeInsets.all(AppTheme.spaceM),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(election.title, style: text.titleMedium),
              Text('Phase: ${election.phase}'),
            ],
          ),
        ),
        if (nominations != null)
          Padding(
            padding: const EdgeInsets.only(top: AppTheme.spaceM),
            child: GlassContainer(
              padding: const EdgeInsets.all(AppTheme.spaceM),
              child: Text(
                  'Nominations waiting: ${nominations.where((n) => n.status == 'Submitted' || n.status == 'UnderScrutiny').length}',
                  key: const Key('detail-nominations')),
            ),
          ),
        if (appointments != null)
          Padding(
            padding: const EdgeInsets.only(top: AppTheme.spaceM),
            child: GlassContainer(
              padding: const EdgeInsets.all(AppTheme.spaceM),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text('Appointments', style: text.titleSmall),
                  for (final a in appointments.where((a) => a.isLive))
                    Text('${a.personaName}: ${a.displayName}'),
                ],
              ),
            ),
          ),
        if (copies != null && copies.isNotEmpty)
          Padding(
            padding: const EdgeInsets.only(top: AppTheme.spaceM),
            child: GlassContainer(
              padding: const EdgeInsets.all(AppTheme.spaceM),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(ElectionConstants.keyCopiesTitle,
                      style: text.titleSmall),
                  for (final c in copies) Text(_copyLine(c)),
                  if (copies.any((c) =>
                      c.isMine &&
                      c.confirmedAt == null &&
                      c.destroyedAt == null))
                    Padding(
                      padding: const EdgeInsets.only(top: AppTheme.spaceS),
                      child: ElevatedButton(
                        key: const Key('confirm-copy'),
                        onPressed: () => _confirmCopy(context, ref),
                        child: Text(ElectionConstants.keyCopyConfirmButton
                            .toUpperCase()),
                      ),
                    ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}
