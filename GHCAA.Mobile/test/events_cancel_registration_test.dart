import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ghcaa_mobile/core/constants/app_constants.dart';
import 'package:ghcaa_mobile/features/events/events_service.dart';
import 'package:ghcaa_mobile/screens/member/event_details_screen.dart';

class _FakeEventsService extends EventsService {
  _FakeEventsService() : super(Dio());
  final cancelled = <int>[];

  @override
  Future<bool> cancelRegistration(int registrationId) async {
    cancelled.add(registrationId);
    return true;
  }
}

/// Answers every request with the given status and JSON body, and keeps the last request.
class _FixedAdapter implements HttpClientAdapter {
  _FixedAdapter(this.status, this.body);
  final int status;
  final Object? body;
  RequestOptions? last;

  @override
  void close({bool force = false}) {}

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async {
    last = options;
    return ResponseBody.fromString(body == null ? '' : jsonEncode(body), status, headers: {
      Headers.contentTypeHeader: ['application/problem+json'],
    });
  }
}

void main() {
  // FR-15
  group('EventsService.cancelRegistration', () {
    test('posts to the cancel route and reports success on 204', () async {
      final adapter = _FixedAdapter(204, null);
      final events = EventsService(Dio()..httpClientAdapter = adapter);

      expect(await events.cancelRegistration(7), isTrue);
      expect(adapter.last?.method, 'POST');
      expect(adapter.last?.path, '/events/registrations/7/cancel');
      expect(events.lastCancelError, isNull);
    });

    test('keeps the server reason on a 409', () async {
      final events = EventsService(Dio()
        ..httpClientAdapter = _FixedAdapter(409, {'status': 409, 'detail': 'This registration is already cancelled or rejected.'}));

      expect(await events.cancelRegistration(7), isFalse);
      expect(events.lastCancelError, 'This registration is already cancelled or rejected.');
    });
  });

  late _FakeEventsService service;
  late int refreshes;

  setUp(() {
    service = _FakeEventsService();
    refreshes = 0;
  });

  Future<void> pumpPanel(WidgetTester tester, {String status = 'Approved', bool paid = false}) async {
    await tester.pumpWidget(ProviderScope(
      overrides: [eventsServiceProvider.overrideWithValue(service)],
      child: MaterialApp(
        home: Scaffold(
          body: MyRegistrationPanel(
            registration: {'id': 7, 'eventId': 3, 'status': status},
            eventTitle: 'Reunion',
            requiresPayment: paid,
            onCancelled: () => refreshes++,
          ),
        ),
      ),
    ));
  }

  // FR-15
  testWidgets('confirm then cancel calls the service', (tester) async {
    await pumpPanel(tester);
    await tester.tap(find.byKey(const ValueKey('cancel-registration')));
    await tester.pumpAndSettle();
    await tester.tap(find.text('CANCEL REGISTRATION'));
    await tester.pumpAndSettle();

    expect(service.cancelled, [7]);
    expect(refreshes, 1);
    expect(find.text('Registration cancelled.'), findsOneWidget);
  });

  // FR-15
  testWidgets('dismiss does not call the service', (tester) async {
    await pumpPanel(tester);
    await tester.tap(find.byKey(const ValueKey('cancel-registration')));
    await tester.pumpAndSettle();
    await tester.tap(find.text('CANCEL').last);
    await tester.pumpAndSettle();

    expect(service.cancelled, isEmpty);
    expect(refreshes, 0);
  });

  // FR-15
  testWidgets('paid event confirm shows the refund caution', (tester) async {
    await pumpPanel(tester, paid: true);
    await tester.tap(find.byKey(const ValueKey('cancel-registration')));
    await tester.pumpAndSettle();

    expect(find.textContaining(EventCancelConstants.refundCaution), findsOneWidget);
  });

  // FR-15
  testWidgets('free event confirm leaves the refund caution out', (tester) async {
    await pumpPanel(tester);
    await tester.tap(find.byKey(const ValueKey('cancel-registration')));
    await tester.pumpAndSettle();

    expect(find.textContaining(EventCancelConstants.refundCaution), findsNothing);
  });

  // FR-15
  testWidgets('no cancel action on a cancelled or rejected registration', (tester) async {
    await pumpPanel(tester, status: 'Cancelled');
    expect(find.byKey(const ValueKey('cancel-registration')), findsNothing);
    expect(find.text('YOUR REGISTRATION: CANCELLED'), findsOneWidget);

    await pumpPanel(tester, status: 'Rejected');
    expect(find.byKey(const ValueKey('cancel-registration')), findsNothing);
  });
}
