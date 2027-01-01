import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:ghcaa_mobile/core/api/api_client.dart';
import 'package:ghcaa_mobile/core/theme/app_theme.dart';
import 'package:ghcaa_mobile/features/auth/auth_service.dart';
import 'package:ghcaa_mobile/features/theme/dynamic_theme_service.dart';
import 'package:ghcaa_mobile/screens/member/submit_article_screen.dart';
import 'package:go_router/go_router.dart';

class _ApiAdapter implements HttpClientAdapter {
  final List<RequestOptions> posts = [];

  @override
  void close({bool force = false}) {}

  @override
  Future<ResponseBody> fetch(RequestOptions options,
      Stream<Uint8List>? requestStream, Future<void>? cancelFuture) async {
    final isPost = options.method == 'POST';
    if (isPost) posts.add(options);
    return ResponseBody.fromString(jsonEncode(isPost ? {'id': 1} : []),
        isPost ? 201 : 200,
        headers: {
          Headers.contentTypeHeader: ['application/json'],
        });
  }
}

void main() {
  setUpAll(() => dotenv.testLoad(fileInput: 'PORTAL_TITLE=GHCAA'));

  testWidgets('sends the category shown when the member does not change it',
      (tester) async {
    tester.view.physicalSize = const Size(480, 1600);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);

    final adapter = _ApiAdapter();
    final router = GoRouter(routes: [
      GoRoute(path: '/', builder: (_, __) => const Text('list')),
      GoRoute(path: '/submit', builder: (_, __) => const SubmitArticleScreen()),
    ]);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        dioProvider.overrideWithValue(
            Dio(BaseOptions(baseUrl: 'http://test'))..httpClientAdapter = adapter),
        roleProvider.overrideWith((ref) => Future.value('Member')),
        activeSpecialThemeProvider.overrideWith((ref) async => null),
      ],
      child: MaterialApp.router(
          theme: AppTheme.midnightTheme, routerConfig: router),
    ));
    router.push('/submit');
    for (var i = 0; i < 10; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }

    expect(find.text('Regular Portal Update'), findsOneWidget);

    final fields = find.byType(TextFormField);
    for (var i = 0; i < 3; i++) {
      await tester.enterText(fields.at(i), 'Some text');
    }
    await tester.tap(find.text('SUBMIT FOR REVIEW'));
    for (var i = 0; i < 10; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }

    expect(adapter.posts.single.path, '/news/submit');
    expect(adapter.posts.single.data['articleCategory'], 'Regular');
    expect(find.text('list'), findsOneWidget);
  });
}
