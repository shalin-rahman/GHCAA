import 'package:flutter/material.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:ghcaa_mobile/core/theme/app_theme.dart';
import 'package:ghcaa_mobile/features/activity/activity_service.dart';
import 'package:ghcaa_mobile/features/auth/auth_service.dart';
import 'package:ghcaa_mobile/features/theme/dynamic_theme_service.dart';
import 'package:ghcaa_mobile/screens/admin/audit_screen.dart';
import 'package:ghcaa_mobile/screens/member/activity_log_screen.dart';
import 'package:ghcaa_mobile/screens/member/member_activity_history_screen.dart';

import 'helpers/fake_services.dart';

final _log = {
  'id': 1,
  'memberId': 200,
  'activityType': 'Payment Verified',
  'description': 'Registration fee verified',
  'timestamp': '2026-11-05T06:00:00Z',
  'member': {'fullName': 'Rina Akter'},
};

class _ActivityWithRows extends FakeActivityService {
  @override
  Future<List<dynamic>> getMyActivity() async => [_log];
  @override
  Future<List<dynamic>> getGlobalActivity() async => [_log];
}

void main() {
  setUpAll(() => dotenv.testLoad(fileInput: 'PORTAL_TITLE=GHCAA'));

  Future<void> pump(WidgetTester tester, Widget screen) async {
    tester.view.physicalSize = const Size(390, 1400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        activityServiceProvider.overrideWith((ref) => _ActivityWithRows()),
        roleProvider.overrideWith((ref) => Future.value('SuperAdmin')),
        activeSpecialThemeProvider.overrideWith((ref) async => null),
      ],
      child: MaterialApp.router(
        theme: AppTheme.midnightTheme,
        routerConfig: GoRouter(
            routes: [GoRoute(path: '/', builder: (_, __) => screen)]),
      ),
    ));
    for (var i = 0; i < 5; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }
  }

  testWidgets('admin audit shows the type, member and date', (tester) async {
    await pump(tester, const AdminAuditScreen());

    expect(find.text('Payment Verified'), findsOneWidget);
    expect(find.textContaining('Member: Rina Akter (#200)'), findsOneWidget);
    expect(find.textContaining('05-11-2026'), findsOneWidget);
  });

  for (final (name, screen) in [
    ('activity log', const ActivityLogScreen()),
    ('activity history', const MemberActivityHistoryScreen()),
  ]) {
    testWidgets('$name shows the type, description and date', (tester) async {
      await pump(tester, screen);

      expect(find.text('PAYMENT VERIFIED'), findsOneWidget);
      expect(find.textContaining('Registration fee verified'), findsOneWidget);
      expect(find.textContaining('05-11-2026'), findsOneWidget);
    });
  }
}
