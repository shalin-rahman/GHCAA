import 'dart:io';
import 'dart:math';

import 'package:flutter/foundation.dart';
import 'package:image/image.dart' as img;

/// Same limit the API applies before it stores a photo (NFR-P4).
const int maxUploadImageBytes = 350 * 1024;

const int _startQuality = 85;
const int _lowestQuality = 65;
const int _smallestSide = 320;

/// Returns the path of an image no larger than [maxUploadImageBytes].
///
/// A file already under the limit keeps its path. A larger one is written next to the original as
/// a JPEG. A file that cannot be decoded keeps its path, and the API decides what to do with it.
Future<String> limitImageSize(String path) async {
  final file = File(path);
  if (await file.length() <= maxUploadImageBytes) return path;

  final smaller = await compute(shrinkToLimit, await file.readAsBytes());
  if (smaller == null) return path;

  final target = File('${path.replaceFirst(RegExp(r'\.[^./\\]*$'), '')}_small.jpg');
  await target.writeAsBytes(smaller, flush: true);
  return target.path;
}

/// Lowers the JPEG quality first, then the dimensions. Returns null when the bytes are not an image.
Uint8List? shrinkToLimit(Uint8List bytes) {
  img.Image? image;
  try {
    image = img.decodeImage(bytes);
  } catch (_) {
    return null;
  }
  if (image == null) return null;
  image = img.bakeOrientation(image);
  if (image.hasAlpha) {
    // JPEG has no transparency; without a white base a clear background turns black.
    final base = img.Image(width: image.width, height: image.height)
      ..clear(img.ColorRgb8(255, 255, 255));
    image = img.compositeImage(base, image);
  }

  while (true) {
    for (var quality = _startQuality; quality >= _lowestQuality; quality -= 10) {
      final encoded = img.encodeJpg(image!, quality: quality);
      if (encoded.length <= maxUploadImageBytes) return encoded;
    }
    if (max(image!.width, image.height) <= _smallestSide) return null;
    image = img.copyResize(image,
        width: max(1, (image.width * 0.8).round()),
        height: max(1, (image.height * 0.8).round()),
        interpolation: img.Interpolation.average);
  }
}
