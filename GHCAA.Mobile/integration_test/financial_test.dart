import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';

import 'sign_in.dart';

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  group('Financial Portal E2E (Mobile)', () {
    testWidgets('Member should view payment history from seeded ledger', (tester) async {
      // app.main() installs a global ErrorWidget.builder override as part of
      // normal bootstrap. The test binding checks it's unchanged the moment
      // this test body returns, before any addTearDown callback runs, so
      // restore it inline at the end instead.
      final originalErrorWidgetBuilder = ErrorWidget.builder;

      // 1. Launch App & Login
      await launchAndSignIn(tester);

      // 2. Open Financials from the dashboard grid
      // The dashboard grid extends past the visible window height, so
      // 'Payments' can render below the viewport (hit-test warning: offset
      // outside the render tree bounds) unless the containing scrollable
      // brings it into view first.
      await tester.ensureVisible(find.text('Payments'));
      await tester.pump();
      await tester.tap(find.text('Payments'));
      await tester.pump();
      // ledgerProvider/duesProvider/savedMethodsProvider are real async
      // fetches that don't schedule a frame while pending, so a bare
      // pumpAndSettle can return before the ledger row actually renders.
      // Poll instead.
      await pumpUntilFound(tester, find.textContaining('2,500.00'));
      await tester.pumpAndSettle();

      // 3. Verify the two payments the Visual profile seeds for this member.
      // The currency symbol comes from the org config, so match the amount only.
      // A plain '500.00' would also match '2,500.00'.
      expect(find.textContaining('2,500.00'), findsOneWidget);
      expect(find.textContaining(RegExp(r'(^|[^\d,])500\.00$')), findsOneWidget);

      ErrorWidget.builder = originalErrorWidgetBuilder;
    });
  });
}
