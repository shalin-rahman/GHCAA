import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';

import 'sign_in.dart';

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  group('Payments Screen (Mobile)', () {
    testWidgets('Member with no dues cannot start a payment', (tester) async {
      // app.main() replaces ErrorWidget.builder; see launchAndSignIn.
      final originalErrorWidgetBuilder = ErrorWidget.builder;

      // 1. Launch App & Login
      await launchAndSignIn(tester);

      // 2. Open Financials
      await tester.ensureVisible(find.text('Payments'));
      await tester.pump();
      await tester.tap(find.text('Payments'));
      await tester.pump();

      // 3. The seeded member owes nothing and the Visual profile has no online
      // gateway, so the DGePay steps cannot be reached from here.
      final payButton = find.widgetWithText(ElevatedButton, 'PAY OUTSTANDING');
      await pumpUntilFound(tester, payButton);
      await tester.pumpAndSettle();
      expect(payButton, findsOneWidget);
      expect(tester.widget<ElevatedButton>(payButton).onPressed, isNull);

      ErrorWidget.builder = originalErrorWidgetBuilder;
    });
  });
}
