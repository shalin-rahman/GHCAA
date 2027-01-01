import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';

import 'sign_in.dart';

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  group('Member Journey E2E', () {
    testWidgets('Full Member Lifecycle: Login to Profile Verification', (tester) async {
      usePhoneWindow(tester);

      // app.main() installs a global ErrorWidget.builder override
      // (see setupErrorHandlers()) as part of normal bootstrap. The test
      // binding asserts ErrorWidget.builder is unchanged when the test body
      // returns, before any addTearDown callback runs, so restore it inline
      // at the end of this test rather than via addTearDown.
      final originalErrorWidgetBuilder = ErrorWidget.builder;

      // 1. Launch the app and log in
      await launchAndSignIn(tester);

      // 2. Dashboard Verification
      expect(find.text(seededDisplayName), findsOneWidget);
      expect(find.text('AUTHORIZED ACCESS'), findsOneWidget);

      // 3. Directory Navigation
      await tester.tap(find.text('Alumni Directory'));
      await tester.pumpAndSettle(const Duration(seconds: 3));

      expect(find.text('Member Directory'), findsOneWidget);

      // 4. Return to Dashboard and open Profile via drawer
      // AppScaffold deliberately omits a back button on '/directory' (it's a
      // bottom-nav tab, not a pushed detail screen), so pageBack() has
      // nothing to find here. Use the same bottom-nav 'Home' tap the app
      // itself relies on for this route.
      await tester.tap(find.text('Home'));
      await tester.pumpAndSettle();

      await openFromDrawer(tester, 'My Profile');

      expect(find.text('My Profile'), findsOneWidget);

      // 5. Forum Navigation via drawer. The Visual profile has no forum
      // categories, so the screen shows its empty state.
      await tester.tap(find.text('Home'));
      await tester.pumpAndSettle();

      await openFromDrawer(tester, 'Discussions');
      final emptyForum = find.text('No discussion categories found.');
      await pumpUntilFound(tester, emptyForum);

      expect(emptyForum, findsOneWidget);

      // 6. Logout Flow (return to dashboard first)
      await tester.tap(find.text('Home'));
      await tester.pumpAndSettle();

      await tester.tap(find.byIcon(Icons.power_settings_new));
      await tester.pumpAndSettle();

      await tester.tap(find.text('LOGOUT'));
      await tester.pump();
      for (var i = 0; i < 50 && find.text('GHCAA AUTHENTICATION').evaluate().isEmpty; i++) {
        await tester.pump(const Duration(milliseconds: 200));
      }

      // Verify back at login. Router sends a logged-out user to LoginScreen,
      // whose heading is the static 'GHCAA AUTHENTICATION', not branding text.
      expect(find.text('GHCAA AUTHENTICATION'), findsOneWidget);

      ErrorWidget.builder = originalErrorWidgetBuilder;
    });
  });
}
