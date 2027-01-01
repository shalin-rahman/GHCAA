import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';

import 'sign_in.dart';

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  group('Article Contribution E2E (Mobile)', () {
    testWidgets('Member can submit an article and see it in Pending state', (tester) async {
      usePhoneWindow(tester);

      // app.main() replaces ErrorWidget.builder; see launchAndSignIn.
      final originalErrorWidgetBuilder = ErrorWidget.builder;

      // 1. Launch & Login
      await launchAndSignIn(tester);

      // 2. Open Articles
      await openFromDrawer(tester, 'Articles');

      // 3. Open the submission form
      await tester.tap(find.text('SUBMIT STORY'));
      await tester.pumpAndSettle();

      // 4. Fill the headline, summary and content, and leave the category as is.
      // The title is unique so a second run on the same database still works.
      final title = 'E2E Article ${DateTime.now().millisecondsSinceEpoch}';
      final fields = find.byType(TextFormField);
      for (final (index, text) in [
        (0, title),
        (1, 'Short summary from the integration test.'),
        (2, 'This article checks that a member can submit a story for review.'),
      ]) {
        await tester.ensureVisible(fields.at(index));
        await tester.enterText(fields.at(index), text);
        await tester.pump();
      }

      // 5. Submit
      final submitButton = find.text('SUBMIT FOR REVIEW');
      await tester.ensureVisible(submitButton);
      await tester.pumpAndSettle();
      await tester.tap(submitButton);
      await tester.pump();

      // 6. The app returns to the list, which shows the new story as pending
      await pumpUntilFound(tester, find.text('Articles & Submissions'));
      await pumpUntilFound(tester, find.text(title));
      await tester.pumpAndSettle();
      expect(find.text('Articles & Submissions'), findsOneWidget);
      expect(find.text(title), findsOneWidget);
      expect(find.text('PENDING'), findsAtLeastNWidgets(1));

      ErrorWidget.builder = originalErrorWidgetBuilder;
    });
  });

  group('Article Moderation E2E (Web via Admin)', () {
    // NOTE: This is documented here for reference.
    // The admin moderation workflow is driven via Playwright:
    // See: GHCAA.Web/tests/e2e/admin-workflow.spec.ts (article-approvals)
  });
}
