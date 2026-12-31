import 'dart:convert';
import 'dart:typed_data';

import 'package:barcode_widget/barcode_widget.dart';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ghcaa_mobile/core/storage/storage_service.dart';
import 'package:ghcaa_mobile/features/auth/auth_service.dart';
import 'package:ghcaa_mobile/features/content/content_service.dart';
import 'package:ghcaa_mobile/features/financials/financial_service.dart';
import 'package:ghcaa_mobile/screens/member/digital_id_screen.dart';
import 'package:go_router/go_router.dart';
import 'package:qr_flutter/qr_flutter.dart';

import 'helpers/fake_services.dart';

/// Keeps the last request and answers it with the given JSON.
class _RecordingAdapter implements HttpClientAdapter {
  _RecordingAdapter(this.reply);
  final Object reply;
  RequestOptions? request;

  @override
  void close({bool force = false}) {}

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? requestStream,
      Future<void>? cancelFuture) async {
    request = options;
    return ResponseBody.fromString(jsonEncode(reply), 200, headers: {
      Headers.contentTypeHeader: [Headers.jsonContentType],
    });
  }
}

void main() {
  test('FR-48: notices are read by their post type', () async {
    final adapter = _RecordingAdapter([
      {'id': 1, 'title': 'AGM notice'},
    ]);
    final notices =
        await NewsService(Dio()..httpClientAdapter = adapter).getLatestNews(postType: 'Notice');

    expect(adapter.request?.path, '/news');
    expect(adapter.request?.queryParameters, {'postType': 'Notice'});
    expect(notices.single['title'], 'AGM notice');
  });

  test('FR-48: a payment is declared with its amount, method and category', () async {
    final adapter = _RecordingAdapter({'id': 7});
    final sent = await FinancialService(Dio()..httpClientAdapter = adapter).recordPayment(
      transactionId: 'TX-77',
      amount: 500,
      paymentMethod: 'bKash',
      financialCategory: 'AnnualFee',
    );

    expect(sent, isTrue);
    expect(adapter.request?.path, '/financials/record-payment');
    final fields = Map.fromEntries((adapter.request!.data as FormData).fields);
    expect(fields['transactionId'], 'TX-77');
    expect(double.parse(fields['amount']!), 500);
    expect(fields['paymentMethod'], 'bKash');
    expect(fields['financialCategory'], 'AnnualFee');
  });

  testWidgets('FR-48: the identity card shows the name, member number and code', (tester) async {
    dotenv.testLoad(fileInput: 'PORTAL_TITLE=GHCAA');
    tester.view.physicalSize = const Size(390, 1200);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);

    final router = GoRouter(routes: [
      GoRoute(path: '/', builder: (context, state) => const DigitalIDScreen()),
    ]);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        userProfileProvider.overrideWith(
            (ref) => {'fullName': 'Test Member', 'membershipNumber': 'GHC-0042'}),
        roleProvider.overrideWith((ref) => Future.value('Member')),
        storageServiceProvider.overrideWith((ref) => FakeStorageService()),
        authServiceProvider.overrideWith((ref) => FakeAuthService()),
      ],
      child: MaterialApp.router(routerConfig: router),
    ));
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 500));

    expect(find.text('Test Member'), findsOneWidget);
    // The barcode paints the number itself, so there is no text widget to find.
    final barcode = tester.widget<BarcodeWidget>(find.byType(BarcodeWidget));
    expect(utf8.decode(barcode.data), 'GHC-0042');
    expect(find.byType(QrImageView), findsOneWidget);
  });
}
