import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:ghcaa_mobile/core/api/governance_api.dart';
import 'package:ghcaa_mobile/core/theme/app_theme.dart';
import 'package:ghcaa_mobile/features/auth/auth_service.dart';
import 'package:ghcaa_mobile/features/theme/dynamic_theme_service.dart';
import 'package:ghcaa_mobile/screens/member/governance_screen.dart';

class _FakeGovernanceApi extends GovernanceApi {
  _FakeGovernanceApi(this.amendments, {this.refusal}) : super(Dio());

  final List<dynamic> amendments;
  final String? refusal;
  final votes = <(int, bool)>[];

  @override
  Future<Map<String, dynamic>> getCurrentEC() async => {
        'period': {'title': 'Executive Committee', 'startDate': '2026-01-01T00:00:00'},
        'members': <dynamic>[],
      };

  @override
  Future<Map<String, dynamic>> getCurrentConstitution() async =>
      {'id': 1, 'version': '4.0', 'content': 'In force', 'effectiveDate': '2025-03-12T00:00:00'};

  @override
  Future<List<dynamic>> getAmendments() async => amendments;

  @override
  Future<String?> voteOnAmendment(int proposalId, bool isFor, {String? comments}) async {
    votes.add((proposalId, isFor));
    return refusal;
  }
}

Map<String, dynamic> _proposal(int id, int opensInDays, int closesInDays) {
  String at(int days) =>
      DateTime.now().toUtc().add(Duration(days: days)).toIso8601String().replaceAll('Z', '');
  return {
    'id': id,
    'version': '$id.0',
    'content': 'Proposed article',
    'changeSummary': 'Change $id',
    'votingOpensOn': at(opensInDays),
    'votingClosesOn': at(closesInDays),
  };
}

void main() {
  setUpAll(() => dotenv.testLoad(fileInput: 'PORTAL_TITLE=GHCAA'));

  Future<void> settle(WidgetTester tester) async {
    for (var i = 0; i < 6; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }
  }

  Future<void> open(WidgetTester tester, _FakeGovernanceApi api) async {
    tester.view.physicalSize = const Size(390, 1600);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        governanceApiProvider.overrideWith((ref) => api),
        roleProvider.overrideWith((ref) => Future.value('Member')),
        activeSpecialThemeProvider.overrideWith((ref) async => null),
      ],
      child: MaterialApp.router(
        theme: AppTheme.midnightTheme,
        routerConfig: GoRouter(routes: [
          GoRoute(path: '/', builder: (_, __) => const GovernanceScreen()),
        ]),
      ),
    ));
    await settle(tester);
    await tester.tap(find.text('CONSTITUTION'));
    await settle(tester);
  }

  testWidgets('FR-36: only an amendment whose voting is open is shown, and the vote names it', (tester) async {
    final api = _FakeGovernanceApi([_proposal(5, -3, -1), _proposal(6, -1, 1), _proposal(7, 1, 3)]);
    await open(tester, api);

    expect(find.text('Change 6'), findsOneWidget);
    expect(find.text('SUPPORT'), findsOneWidget);

    await tester.tap(find.text('SUPPORT'));
    await settle(tester);

    expect(api.votes, [(6, true)]);
    expect(find.text('Your vote has been recorded.'), findsOneWidget);
  });

  testWidgets('FR-36: no vote buttons without an open amendment', (tester) async {
    await open(tester, _FakeGovernanceApi([]));

    expect(find.text('READ FULL CONSTITUTION'), findsOneWidget);
    expect(find.text('SUPPORT'), findsNothing);
  });

  testWidgets('FR-36: a refused vote shows the server reason', (tester) async {
    const reason = 'You have already voted on this amendment.';
    await open(tester, _FakeGovernanceApi([_proposal(6, -1, 1)], refusal: reason));

    await tester.tap(find.text('OPPOSE'));
    await settle(tester);

    expect(find.text(reason), findsOneWidget);
  });
}
