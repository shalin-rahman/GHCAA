import 'dart:io';
import 'dart:math';
import 'dart:typed_data';

import 'package:flutter_test/flutter_test.dart';
import 'package:ghcaa_mobile/core/utils/image_size_limit.dart';
import 'package:image/image.dart' as img;

/// Random pixels do not compress, so the file stays large.
Uint8List _noisePng(int side) {
  final random = Random(1);
  final image = img.Image(width: side, height: side);
  for (final pixel in image) {
    pixel.setRgb(random.nextInt(256), random.nextInt(256), random.nextInt(256));
  }
  return img.encodePng(image);
}

void main() {
  late Directory folder;

  setUp(() => folder = Directory.systemTemp.createTempSync('image_limit'));
  tearDown(() => folder.deleteSync(recursive: true));

  File write(String name, List<int> bytes) =>
      File('${folder.path}/$name')..writeAsBytesSync(bytes);

  test('FR-50: a photo over 350 KB is made smaller before upload', () async {
    final photo = write('photo.png', _noisePng(900));
    expect(photo.lengthSync(), greaterThan(maxUploadImageBytes));

    final path = await limitImageSize(photo.path);

    expect(path, endsWith('photo_small.jpg'));
    expect(File(path).lengthSync(), lessThanOrEqualTo(maxUploadImageBytes));
    expect(img.decodeJpg(File(path).readAsBytesSync()), isNotNull);
  });

  test('FR-50: a photo under the limit is sent as it is', () async {
    final photo = write('photo.png', _noisePng(50));
    expect(await limitImageSize(photo.path), photo.path);
  });

  test('a large file that is not an image keeps its path', () async {
    final file = write('note.png', List.filled(maxUploadImageBytes + 1, 7));
    expect(await limitImageSize(file.path), file.path);
  });

  test('a clear background becomes white', () {
    final clear = img.Image(width: 20, height: 20, numChannels: 4);
    final pixel = img.decodeJpg(shrinkToLimit(img.encodePng(clear))!)!.getPixel(10, 10);
    expect(pixel.r, greaterThan(250));
  });
}
