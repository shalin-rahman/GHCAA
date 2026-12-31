import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:ghcaa_mobile/core/theme/app_theme.dart';
import 'package:ghcaa_mobile/features/auth/auth_service.dart';
import 'package:ghcaa_mobile/features/elections/election_service.dart';
import 'package:ghcaa_mobile/features/theme/dynamic_theme_service.dart';
import 'package:ghcaa_mobile/screens/officials/officials_dashboard_screen.dart';
import 'package:ghcaa_mobile/screens/officials/officials_election_detail_screen.dart';

class _FakeElectionService extends ElectionService {
  _FakeElectionService(this.copies) : super(Dio());

  final List<ElectionKeyCopy> copies;
  final confirmed = <int>[];

  @override
  Future<List<ElectionKeyCopy>> getKeyCopies(int id) async => copies;

  @override
  Future<void> confirmKeyCopy(int id) async => confirmed.add(id);
}

ElectionKeyCopy _copy({bool isMine = true, DateTime? confirmedAt}) => ElectionKeyCopy(
    appointmentId: 21,
    holderName: 'Rina',
    recordedAt: DateTime(2026, 10, 1, 10),
    confirmedAt: confirmedAt,
    isMine: isMine);

void main() {
  setUpAll(() => dotenv.testLoad(fileInput: 'PORTAL_TITLE=GHCAA'));

  Future<void> settle(WidgetTester tester) async {
    for (var i = 0; i < 5; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }
  }

  Future<_FakeElectionService> pump(WidgetTester tester, List<ElectionKeyCopy> copies) async {
    tester.view.physicalSize = const Size(390, 1400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final service = _FakeElectionService(copies);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        officialsElectionsProvider.overrideWith((ref) async => [
              const AdminElection(
                  id: 1, title: 'EC 2026', phase: 'Campaign', isActive: true, eligibleVoterCount: 40)
            ]),
        electionServiceProvider.overrideWith((ref) => service),
        roleProvider.overrideWith((ref) => Future.value('ElectionOfficial')),
        activeSpecialThemeProvider.overrideWith((ref) async => null),
      ],
      child: MaterialApp.router(
        theme: AppTheme.midnightTheme,
        routerConfig: GoRouter(routes: [
          GoRoute(path: '/', builder: (_, __) => const OfficialsElectionDetailScreen(electionId: 1)),
        ]),
      ),
    ));
    await settle(tester);
    return service;
  }

  final button = find.byKey(const Key('confirm-copy'));

  testWidgets('37.14a: only the holder of an open copy gets the confirm button', (tester) async {
    await pump(tester, [_copy(isMine: false)]);
    expect(find.textContaining('Rina'), findsOneWidget);
    expect(button, findsNothing);
  });

  testWidgets('37.14a: a confirmed copy has no button and shows its date', (tester) async {
    await pump(tester, [_copy(confirmedAt: DateTime(2026, 10, 2, 9))]);
    expect(find.textContaining('Confirmed 02-10-2026'), findsOneWidget);
    expect(button, findsNothing);
  });

  testWidgets('37.14a: confirming asks first, then records it', (tester) async {
    final service = await pump(tester, [_copy()]);

    await tester.tap(button);
    await settle(tester);
    expect(service.confirmed, isEmpty);
    await tester.tap(find.text('CONFIRM MY COPY').last);
    await settle(tester);

    expect(service.confirmed, [1]);
  });
}
