// Temporary: points the app at the laptop through adb reverse. Delete after the check.
import 'package:flutter/material.dart';
import 'package:flutter_dotenv/flutter_dotenv.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'core/bootstrap/firebase_bootstrap.dart';
import 'main.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await dotenv.load(fileName: '.env');
  dotenv.env['BASE_API_URL'] = 'http://localhost:5087/api';
  await initFirebase();
  runApp(const ProviderScope(child: AlumniApp()));
}
