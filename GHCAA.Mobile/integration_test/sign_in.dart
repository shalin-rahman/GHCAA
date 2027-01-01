import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ghcaa_mobile/core/storage/storage_service.dart';
import 'package:ghcaa_mobile/main.dart' as app;

/// Member 202 in the Visual seed profile, which scripts/visual-check.ps1 starts.
const seededUsername = '2512006';
const seededPassword = '2512006';
const seededDisplayName = 'SUBRATA DAS';

/// Pumps in real time until [finder] matches or about ten seconds pass. API
/// calls do not schedule frames, so pumpAndSettle alone can return too early.
Future<void> pumpUntilFound(WidgetTester tester, Finder finder) async {
  for (var i = 0; i < 50 && finder.evaluate().isEmpty; i++) {
    await tester.pump(const Duration(milliseconds: 200));
  }
}

/// AppScaffold hides its drawer at width 600 and above, and the Windows test
/// window is wider than that.
void usePhoneWindow(WidgetTester tester) {
  tester.view.physicalSize = const Size(480, 900);
  tester.view.devicePixelRatio = 1.0;
  addTearDown(tester.view.resetPhysicalSize);
  addTearDown(tester.view.resetDevicePixelRatio);
}

/// Starts the app and signs in as the seeded member.
///
/// app.main() replaces ErrorWidget.builder, and the test binding checks it
/// before any addTearDown callback runs. Each test must save the builder
/// first and restore it as the last line of its body.
Future<void> launchAndSignIn(WidgetTester tester) async {
  // A token saved by an earlier run stays in Windows secure storage and would
  // skip the login form.
  await StorageService().clearAll();

  app.main();
  await tester.pump();
  await pumpUntilFound(tester, find.byType(TextField));

  await tester.enterText(find.byType(TextField).first, seededUsername);
  await tester.enterText(find.byType(TextField).last, seededPassword);
  // Entering text can shift the layout, so pump before computing the tap offset.
  await tester.pump(const Duration(milliseconds: 300));
  // "LOGIN" is both a section header and the button label.
  await tester.tap(find.widgetWithText(ElevatedButton, 'LOGIN'));
  await tester.pumpAndSettle(const Duration(seconds: 5));
  await pumpUntilFound(tester, find.text(seededDisplayName));
}

/// Opens the drawer from the dashboard and taps [label].
Future<void> openFromDrawer(WidgetTester tester, String label) async {
  await tester.tap(find.byIcon(Icons.menu_rounded));
  await tester.pump();
  // The menu waits for the role to load.
  await pumpUntilFound(tester, find.text(label));
  // Let the drawer finish sliding in, or the tap can miss.
  await tester.pumpAndSettle();
  await tester.ensureVisible(find.text(label));
  await tester.pumpAndSettle();
  await tester.tap(find.text(label));
  await tester.pumpAndSettle(const Duration(seconds: 3));
}
