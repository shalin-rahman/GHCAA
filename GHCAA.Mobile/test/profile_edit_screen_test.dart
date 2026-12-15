import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:ghcaa_mobile/features/auth/auth_service.dart';
import 'package:ghcaa_mobile/features/files/file_service.dart';
import 'package:ghcaa_mobile/features/lookups/dropdown_service.dart';
import 'package:ghcaa_mobile/screens/member/profile_edit_screen.dart';

import 'helpers/fake_services.dart';

class _EmptyDropdownService implements DropdownService {
  @override
  Future<List<Map<String, String>>> getOptions(String group) async => [];
  @override
  Future<List<Map<String, String>>> getSubjectOptions(String? degree) async =>
      [];
}

class _RecordingAuthService extends FakeAuthService {
  Map<String, dynamic>? saved;

  @override
  Future<bool> updateProfile(Map<String, dynamic> data) async {
    saved = data;
    return true;
  }
}

void main() {
  testWidgets('email preference switch is saved', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 3.0;
    addTearDown(tester.view.reset);

    final auth = _RecordingAuthService();
    final router = GoRouter(routes: [
      GoRoute(path: '/', builder: (context, state) => const Scaffold()),
      GoRoute(
          path: '/edit',
          builder: (context, state) => const ProfileEditScreen()),
    ], initialLocation: '/');

    await tester.pumpWidget(ProviderScope(
      overrides: [
        userProfileProvider.overrideWith((ref) => {
              'id': 1,
              'fullName': 'Member',
              'mobileNo': '01700000000',
              'email': 'member@example.com',
              'nid': '1234567890',
              'notifyEventCreation': true,
              'notifyParticipationApproval': true,
              'notifyRegistrationUpdate': true,
              'notifyRelevantUpdates': true,
              'notifyCommitteeChanges': true,
            }),
        authServiceProvider.overrideWith((ref) => auth),
        dropdownDataProvider.overrideWith((ref) => _EmptyDropdownService()),
        fileServiceProvider.overrideWith((ref) => FakeFileService()),
      ],
      child: MaterialApp.router(routerConfig: router),
    ));
    router.push('/edit');
    await tester.pump();
    await tester.pump();
    await tester.pump();

    final committee = find.widgetWithText(SwitchListTile, 'COMMITTEE CHANGES');
    await tester.ensureVisible(committee);
    await tester.tap(committee);
    await tester.pump();

    final save = find.text('SAVE CHANGES');
    await tester.ensureVisible(save);
    await tester.tap(save);
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));

    expect(auth.saved, isNotNull);
    expect(auth.saved!['notifyCommitteeChanges'], isFalse);
    expect(auth.saved!['notifyEventCreation'], isTrue);
    expect(auth.saved!['notifyRelevantUpdates'], isTrue);
  });

  group('NID validation', () {
    test('accepts 10, 13 and 17 digits', () {
      expect(isValidNid('1234567890'), isTrue);
      expect(isValidNid('1234567890123'), isTrue);
      expect(isValidNid('12345678901234567'), isTrue);
    });

    test('rejects other values', () {
      expect(isValidNid('123456789'), isFalse);
      expect(isValidNid('12345678901'), isFalse);
      expect(isValidNid('1234567890123456'), isFalse);
      expect(isValidNid('IMPORT-1-12345'), isFalse);
      expect(isValidNid(null), isFalse);
    });
  });
}
