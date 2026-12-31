import '../../core/utils/image_size_limit.dart';
import '../../core/widgets/custom_network_image.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import 'package:flutter/services.dart';
import '../../core/theme/app_theme.dart';
import '../../core/config/app_config.dart';
import '../../core/widgets/app_scaffold.dart';
import '../../core/widgets/app_date_picker.dart';
import '../../features/content/content_service.dart';
import '../../features/auth/auth_service.dart';
import '../../core/utils/app_utils.dart';
import '../../core/services/org_config_service.dart';
import '../../core/widgets/admin_action_circle.dart';
import '../../core/widgets/app_search_field.dart';
import '../../core/widgets/empty_state_widget.dart';
import '../../core/widgets/logo_spinner.dart';
import '../../core/models/paged_list.dart';
import '../../core/utils/paged_list_notifier.dart';
import '../../core/widgets/load_more_footer.dart';
import '../../core/widgets/glass_tile.dart';
import '../../core/widgets/confirm_dialog.dart';

final galleryItemsProvider =
    AsyncNotifierProvider.autoDispose<PagedListNotifier, PagedList>(() => PagedListNotifier((ref, page) async {
  final role = await ref.read(authServiceProvider).getRole();
  final isAdmin = role.isStaffAdminRole;
  return ref.read(galleryServiceProvider).getGalleriesPage(page, onlyActive: !isAdmin);
}));

final myAlbumsProvider = FutureProvider.autoDispose<List<dynamic>>((ref) async {
  return ref.read(galleryServiceProvider).getMyAlbums();
});

final gallerySearchQueryProvider =
    StateProvider.autoDispose<String>((ref) => "");

class GalleryScreen extends ConsumerStatefulWidget {
  const GalleryScreen({super.key});

  @override
  ConsumerState<GalleryScreen> createState() => _GalleryScreenState();
}

class _GalleryScreenState extends ConsumerState<GalleryScreen> {
  final TextEditingController _searchController = TextEditingController();
  // One shared busy-set per gallery card: toggle/upload/delete all act on the same
  // card and reload the same list afterward, so they shouldn't overlap each other either.
  final Set<int> _busyGalleryIds = {};
  final Set<int> _busyAlbumIds = {};

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  void _showImagePreview(BuildContext context, String? url) {
    if (url == null) return;
    showDialog(
      context: context,
      builder: (context) => Dialog(
        backgroundColor: Colors.black.withValues(alpha: 0.9),
        insetPadding: const EdgeInsets.all(0),
        child: Stack(
          alignment: Alignment.topRight,
          children: [
            Center(
              child: InteractiveViewer(
                child: CustomNetworkImage(
                  imageUrl: url,
                  fit: BoxFit.contain,
                  borderRadius: 0,
                  placeholderBuilder: (_) => Center(child: LogoSpinner.small()),
                  errorBuilder: (_) => Container(
                    padding: const EdgeInsets.all(AppTheme.spaceXXL),
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.broken_image_rounded,
                            size: AppTheme.spaceXXL, color: Colors.white24),
                        const SizedBox(height: AppTheme.spaceM),
                        Text('Image not available',
                            style: Theme.of(context)
                                .textTheme
                                .labelSmall
                                ?.copyWith(color: Colors.white24)),
                      ],
                    ),
                  ),
                ),
              ),
            ),
            Padding(
              padding: const EdgeInsets.all(AppTheme.spaceL),
              child: IconButton(
                icon: const Icon(Icons.close_fullscreen_rounded,
                    color: AppTheme.royalGold, size: 28),
                onPressed: () => Navigator.pop(context),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _createGallery({Map<String, dynamic>? existing}) async {
    final isEditing = existing != null;
    final titleCtrl = TextEditingController(text: existing?['title'] ?? '');
    final descCtrl =
        TextEditingController(text: existing?['description'] ?? '');
    final locCtrl = TextEditingController(text: existing?['location'] ?? '');
    DateTime selectedDate = existing?['eventDate'] != null
        ? DateTime.parse(existing!['eventDate'])
        : DateTime.now();

    final result = await showDialog<bool>(
      context: context,
      builder: (context) => StatefulBuilder(
        builder: (context, setState) => AlertDialog(
          backgroundColor: AppTheme.deepCharcoal,
          surfaceTintColor: Colors.transparent,
          shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(20),
              side: const BorderSide(color: AppTheme.glassBorder)),
          title: Center(
              child: Text(isEditing ? 'EDIT ALBUM INFO' : 'CREATE NEW GALLERY',
                  style: Theme.of(context)
                      .textTheme
                      .labelLarge
                      ?.copyWith(letterSpacing: 2))),
          content: SingleChildScrollView(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                const SizedBox(height: AppTheme.spaceM),
                TextField(
                    controller: titleCtrl,
                    decoration: const InputDecoration(
                        labelText: 'Gallery Title',
                        prefixIcon: Icon(Icons.collections_bookmark_rounded))),
                const SizedBox(height: AppTheme.spaceM),
                TextField(
                    controller: descCtrl,
                    decoration: const InputDecoration(
                        labelText: 'Description',
                        prefixIcon: Icon(Icons.notes_rounded)),
                    maxLines: 2),
                const SizedBox(height: AppTheme.spaceM),
                TextField(
                    controller: locCtrl,
                    decoration: const InputDecoration(
                        labelText: 'Location',
                        prefixIcon: Icon(Icons.pin_drop_rounded))),
                const SizedBox(height: AppTheme.spaceXL),
                Text('EVENT DATE',
                    style: Theme.of(context).textTheme.labelSmall?.copyWith(
                        color: AppTheme.royalGold,
                        letterSpacing: 1.5,
                        fontSize: 8)),
                const SizedBox(height: AppTheme.spaceM),
                GestureDetector(
                  onTap: () async {
                    final picked = await showAppDatePicker(
                      context: context,
                      initialDate: selectedDate,
                      firstDate: DateTime(1960),
                      lastDate: DateTime.now(),
                    );
                    if (picked != null) setState(() => selectedDate = picked);
                  },
                  child: Container(
                    padding: const EdgeInsets.all(AppTheme.spaceM),
                    decoration: BoxDecoration(
                        color: AppTheme.obsidianBlack,
                        borderRadius: BorderRadius.circular(AppTheme.radiusM),
                        border: Border.all(color: AppTheme.glassBorder)),
                    child: Row(
                      children: [
                        const Icon(Icons.event_available_rounded,
                            size: 18, color: AppTheme.royalGold),
                        const SizedBox(width: AppTheme.spaceM),
                        Text(
                            AppUtils.formatDate(
                              selectedDate,
                              format:
                                  ref.read(orgDateFormatProvider).identifier,
                            ),
                            style: Theme.of(context)
                                .textTheme
                                .bodyMedium
                                ?.copyWith(fontWeight: FontWeight.bold)),
                        const Spacer(),
                        const Text('EDIT',
                            style: TextStyle(
                                color: AppTheme.royalGold,
                                fontSize: 10,
                                fontWeight: FontWeight.w900)),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),
          actions: [
            TextButton(
                onPressed: () => Navigator.pop(context),
                child: const Text('CANCEL',
                    style: TextStyle(color: Colors.white38))),
            ElevatedButton(
              onPressed: () => Navigator.pop(context, true),
              child: Text(isEditing ? 'SAVE CHANGES' : 'CREATE GALLERY'),
            ),
          ],
        ),
      ),
    );

    if (result == true && titleCtrl.text.isNotEmpty) {
      final payload = {
        'title': titleCtrl.text,
        'description': descCtrl.text,
        'location': locCtrl.text,
        'eventDate': AppUtils.toWire(selectedDate),
        'isActive': existing?['isActive'] ?? true,
        'isFeatured': existing?['isFeatured'] ?? false,
      };
      final success = isEditing
          ? await ref
              .read(galleryServiceProvider)
              .updateGallery(existing['id'], payload)
          : await ref.read(galleryServiceProvider).createGallery(payload);
      if (success) {
        ref.invalidate(galleryItemsProvider);
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(SnackBar(
              content: Text(isEditing
                  ? 'Album updated successfully.'
                  : 'Gallery created successfully.')));
        }
      }
    }
  }

  Future<void> _toggleActive(int id) async {
    if (_busyGalleryIds.contains(id)) return;
    setState(() => _busyGalleryIds.add(id));
    try {
      final result = await ref.read(galleryServiceProvider).toggleActive(id);
      if (result != null) {
        ref.invalidate(galleryItemsProvider);
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(SnackBar(
              content: Text('Album is now ${result ? 'Public' : 'Hidden'}.')));
        }
      }
    } finally {
      if (mounted) setState(() => _busyGalleryIds.remove(id));
    }
  }

  Future<void> _toggleFeatured(int id) async {
    if (_busyGalleryIds.contains(id)) return;
    setState(() => _busyGalleryIds.add(id));
    try {
      final result = await ref.read(galleryServiceProvider).toggleFeatured(id);
      if (result != null) {
        ref.invalidate(galleryItemsProvider);
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(SnackBar(
              content:
                  Text('Album is now ${result ? 'Featured' : 'Regular'}.')));
        }
      }
    } finally {
      if (mounted) setState(() => _busyGalleryIds.remove(id));
    }
  }

  Future<void> _uploadPhotos(int galleryId) async {
    if (_busyGalleryIds.contains(galleryId)) return;
    final picker = ImagePicker();
    final images = await picker.pickMultiImage(
        maxWidth: 1920, maxHeight: 1920, imageQuality: 85);
    if (images.isEmpty) return;

    if (!mounted) return;
    setState(() => _busyGalleryIds.add(galleryId));
    ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Uploading ${images.length} photos...')));

    try {
      final uploadedPaths = <String>[];
      for (final img in images) {
        final path =
            await ref.read(galleryServiceProvider).uploadPhoto(await limitImageSize(img.path));
        if (path != null) uploadedPaths.add(path);
      }

      if (uploadedPaths.isNotEmpty) {
        final success = await ref
            .read(galleryServiceProvider)
            .addPhotosToGallery(galleryId, uploadedPaths);
        if (success) {
          ref.invalidate(galleryItemsProvider);
          if (mounted) {
            ScaffoldMessenger.of(context).showSnackBar(
                const SnackBar(content: Text('Photos added successfully.')));
          }
        }
      }
    } finally {
      if (mounted) setState(() => _busyGalleryIds.remove(galleryId));
    }
  }

  Future<void> _createAlbum() async {
    final titleCtrl = TextEditingController();
    final descCtrl = TextEditingController();

    final result = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        backgroundColor: AppTheme.deepCharcoal,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(20),
            side: const BorderSide(color: AppTheme.glassBorder)),
        title: Center(
            child: Text('CREATE MY ALBUM',
                style: Theme.of(context)
                    .textTheme
                    .labelLarge
                    ?.copyWith(letterSpacing: 2))),
        content: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const SizedBox(height: AppTheme.spaceM),
              TextField(
                  controller: titleCtrl,
                  decoration: const InputDecoration(
                      labelText: 'Album Title',
                      prefixIcon: Icon(Icons.collections_bookmark_rounded))),
              const SizedBox(height: AppTheme.spaceM),
              TextField(
                  controller: descCtrl,
                  decoration: const InputDecoration(
                      labelText: 'Description',
                      prefixIcon: Icon(Icons.notes_rounded)),
                  maxLines: 2),
            ],
          ),
        ),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(context),
              child: const Text('CANCEL',
                  style: TextStyle(color: Colors.white38))),
          ElevatedButton(
            onPressed: () => Navigator.pop(context, true),
            child: const Text('CREATE ALBUM'),
          ),
        ],
      ),
    );

    if (result == true && titleCtrl.text.isNotEmpty) {
      final success = await ref.read(galleryServiceProvider).createAlbum(
          titleCtrl.text, descCtrl.text.isEmpty ? null : descCtrl.text);
      if (success) {
        ref.invalidate(myAlbumsProvider);
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
              const SnackBar(content: Text('Album submitted for review.')));
        }
      }
    }
  }

  Future<void> _addPhotoToAlbum(int albumId) async {
    if (_busyAlbumIds.contains(albumId)) return;
    final picker = ImagePicker();
    final images = await picker.pickMultiImage(
        maxWidth: 1920, maxHeight: 1920, imageQuality: 85);
    if (images.isEmpty) return;

    if (!mounted) return;
    setState(() => _busyAlbumIds.add(albumId));
    ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Uploading ${images.length} photos...')));

    try {
      var successCount = 0;
      for (final img in images) {
        final success = await ref
            .read(galleryServiceProvider)
            .addPhotoToAlbum(albumId, await limitImageSize(img.path));
        if (success) successCount++;
      }

      if (successCount > 0) {
        ref.invalidate(myAlbumsProvider);
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(SnackBar(
              content: Text('$successCount photo(s) submitted for review.')));
        }
      }
    } finally {
      if (mounted) setState(() => _busyAlbumIds.remove(albumId));
    }
  }

  Widget _albumStatusChip(String status) {
    Color color;
    switch (status) {
      case 'Approved':
        color = Colors.greenAccent;
        break;
      case 'Rejected':
        color = Colors.redAccent;
        break;
      default:
        color = AppTheme.royalGold;
    }
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
          color: color.withValues(alpha: 0.12),
          borderRadius: BorderRadius.circular(20),
          border: Border.all(color: color.withValues(alpha: 0.4))),
      child: Text(status.toUpperCase(),
          style: TextStyle(
              color: color,
              fontSize: 9,
              fontWeight: FontWeight.w900,
              letterSpacing: 0.8)),
    );
  }

  Widget _buildMyAlbumsSection(BuildContext context) {
    final myAlbumsAsync = ref.watch(myAlbumsProvider);

    return Padding(
      padding: const EdgeInsets.fromLTRB(
          AppTheme.spaceL, 0, AppTheme.spaceL, AppTheme.spaceL),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text('MY ALBUMS',
                  style: Theme.of(context).textTheme.labelSmall?.copyWith(
                      color: AppTheme.royalGold,
                      letterSpacing: 1.5,
                      fontSize: 10)),
              TextButton.icon(
                onPressed: _createAlbum,
                icon: const Icon(Icons.add_circle_outline_rounded,
                    size: 16, color: AppTheme.royalGold),
                label: const Text('CREATE ALBUM',
                    style: TextStyle(
                        color: AppTheme.royalGold,
                        fontSize: 10,
                        fontWeight: FontWeight.w900)),
              ),
            ],
          ),
          const SizedBox(height: AppTheme.spaceS),
          myAlbumsAsync.when(
            data: (albums) {
              if (albums.isEmpty) {
                return const EmptyStateWidget('You have no albums yet.',
                    icon: Icons.collections_bookmark_outlined, compact: true);
              }
              return Column(
                children: albums.map((album) {
                  final status = (album['status'] ?? 'Pending').toString();
                  final rejectionReason = album['rejectionReason'] as String?;
                  return Padding(
                    padding: const EdgeInsets.only(bottom: AppTheme.spaceS),
                    child: GlassTile(
                      icon: Icons.photo_album_rounded,
                      title: album['title'] ?? 'Untitled Album',
                      subtitle: status == 'Rejected' && rejectionReason != null
                          ? 'Rejected: $rejectionReason'
                          : '${(album['photos'] as List? ?? []).length} photo(s)',
                      trailing: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          _albumStatusChip(status),
                          const SizedBox(width: AppTheme.spaceS),
                          IconButton(
                            icon: const Icon(Icons.add_a_photo_outlined,
                                size: 18, color: AppTheme.royalGold),
                            tooltip: 'Add Photos',
                            onPressed: _busyAlbumIds.contains(album['id'])
                                ? null
                                : () => _addPhotoToAlbum(album['id']),
                          ),
                        ],
                      ),
                      onTap: () {},
                    ),
                  );
                }).toList(),
              );
            },
            loading: () => const Center(child: LogoSpinner(size: 60)),
            error: (e, s) => Text('Error loading albums: $e',
                style: const TextStyle(color: Colors.redAccent, fontSize: 11)),
          ),
        ],
      ),
    );
  }

  Future<void> _confirmDeleteGallery(int id) async {
    if (_busyGalleryIds.contains(id)) return;
    final confirm = await showConfirmDialog(
      context,
      title: 'Delete Gallery',
      message:
          'Are you sure you want to delete this gallery and all its photos? This action cannot be undone.',
      confirmLabel: 'Delete',
      destructive: true,
    );

    if (confirm) {
      setState(() => _busyGalleryIds.add(id));
      try {
        final success =
            await ref.read(galleryServiceProvider).deleteGallery(id);
        if (success) {
          ref.invalidate(galleryItemsProvider);
        }
      } finally {
        if (mounted) setState(() => _busyGalleryIds.remove(id));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final dateFormat = ref.watch(orgDateFormatProvider);
    final galleryAsync = ref.watch(galleryItemsProvider);
    final searchQuery = ref.watch(gallerySearchQueryProvider);
    final roleAsync = ref.watch(roleProvider);
    final isAdmin = roleAsync.value?.isStaffAdminRole ?? false;

    return AppScaffold(
      title: 'Gallery',
      breadcrumb: 'PORTAL > GALLERY',
      floatingActionButton: isAdmin
          ? FloatingActionButton.extended(
              onPressed: () {
                HapticFeedback.lightImpact();
                _createGallery();
              },
              backgroundColor: AppTheme.royalGold,
              icon: const Icon(Icons.add_photo_alternate_rounded,
                  color: Colors.black, size: 20),
              label: Text('ADD GALLERY',
                  style: Theme.of(context)
                      .textTheme
                      .labelLarge
                      ?.copyWith(color: Colors.black, fontSize: 11)),
            )
          : null,
      child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.symmetric(
                horizontal: AppTheme.spaceL, vertical: AppTheme.spaceM),
            child: AppSearchField(
              controller: _searchController,
              hintText: 'Search gallery...',
              onChanged: (v) => ref
                  .read(gallerySearchQueryProvider.notifier)
                  .state = v.toLowerCase(),
              onClear: () {
                _searchController.clear();
                ref.read(gallerySearchQueryProvider.notifier).state = "";
              },
            ),
          ),
          Expanded(
            child: galleryAsync.when(
              data: (paged) {
                final galleries = paged.items;
                final loadMore = ref.read(galleryItemsProvider.notifier).loadMore;
                final filtered = galleries
                    .where((g) => g['title']
                        .toString()
                        .toLowerCase()
                        .contains(searchQuery))
                    .toList();

                if (filtered.isEmpty) {
                  return ListView(
                    padding: const EdgeInsets.fromLTRB(0, 0, 0, 104),
                    children: [
                      _buildMyAlbumsSection(context),
                      const EmptyStateWidget('No galleries found.',
                          icon: Icons.photo_library_outlined),
                      LoadMoreFooter(paged: paged, onLoadMore: loadMore),
                    ],
                  );
                }

                return NotificationListener<ScrollNotification>(
                  onNotification: (n) => loadMoreNearEnd(n, loadMore),
                  child: ListView.builder(
                  padding: const EdgeInsets.fromLTRB(
                      AppTheme.spaceL, 0, AppTheme.spaceL, 104),
                  itemCount: filtered.length + 2,
                  itemBuilder: (context, index) {
                    if (index == 0) return _buildMyAlbumsSection(context);
                    if (index == filtered.length + 1) {
                      return LoadMoreFooter(paged: paged, onLoadMore: loadMore);
                    }
                    final gallery = filtered[index - 1];
                    final photos = gallery['photos'] as List? ?? [];
                    final fullThumb = AppConfig.resolveImageUrl(
                        photos.isNotEmpty ? photos[0]['photoPath'] : null);
                    // Decoded at 400 px anyway, so the 480 px copy loses nothing.
                    final coverThumb = AppConfig.resolveImageUrl(
                            photos.isNotEmpty
                                ? photos[0]['thumbnailPath']
                                : null) ??
                        fullThumb;

                    return Padding(
                      padding: const EdgeInsets.only(bottom: AppTheme.spaceXL),
                      child: Card(
                        margin: EdgeInsets.zero,
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            if (fullThumb != null)
                              Stack(
                                children: [
                                  GestureDetector(
                                    onTap: () =>
                                        _showImagePreview(context, fullThumb),
                                    child: AspectRatio(
                                      aspectRatio: 16 / 9,
                                      child: ClipRRect(
                                        borderRadius:
                                            const BorderRadius.vertical(
                                                top: Radius.circular(
                                                    AppTheme.radiusL)),
                                        child: CustomNetworkImage(
                                            imageUrl: coverThumb!,
                                            fit: BoxFit.cover,
                                            borderRadius: 0,
                                            decodeSize: 400,
                                            errorBuilder: (_) => Container(
                                                color: Colors.black12,
                                                child: const Icon(
                                                    Icons
                                                        .image_not_supported_outlined,
                                                    color: Colors.white10))),
                                      ),
                                    ),
                                  ),
                                  if (isAdmin)
                                    Positioned(
                                      top: AppTheme.spaceS + 4,
                                      right: AppTheme.spaceS + 4,
                                      child: Wrap(
                                        spacing: AppTheme.spaceS,
                                        runSpacing: AppTheme.spaceS,
                                        alignment: WrapAlignment.end,
                                        children: [
                                          AdminActionCircle(
                                            icon: (gallery['isActive'] ?? true)
                                                ? Icons.visibility_rounded
                                                : Icons.visibility_off_rounded,
                                            color: (gallery['isActive'] ?? true)
                                                ? AppTheme.royalGold
                                                : Colors.white38,
                                            tooltip:
                                                (gallery['isActive'] ?? true)
                                                    ? 'Hide Album'
                                                    : 'Publish Album',
                                            disabled: _busyGalleryIds
                                                .contains(gallery['id']),
                                            onTap: () =>
                                                _toggleActive(gallery['id']),
                                          ),
                                          AdminActionCircle(
                                            icon:
                                                (gallery['isFeatured'] ?? false)
                                                    ? Icons.star_rounded
                                                    : Icons.star_border_rounded,
                                            color:
                                                (gallery['isFeatured'] ?? false)
                                                    ? AppTheme.royalGold
                                                    : Colors.white38,
                                            tooltip:
                                                (gallery['isFeatured'] ?? false)
                                                    ? 'Unfeature Album'
                                                    : 'Feature Album',
                                            disabled: _busyGalleryIds
                                                .contains(gallery['id']),
                                            onTap: () =>
                                                _toggleFeatured(gallery['id']),
                                          ),
                                          AdminActionCircle(
                                              icon: Icons.edit_rounded,
                                              color: AppTheme.royalGold,
                                              tooltip: 'Edit Album Info',
                                              onTap: () => _createGallery(
                                                  existing: gallery)),
                                          AdminActionCircle(
                                              icon: Icons.upload_file_rounded,
                                              color: AppTheme.royalGold,
                                              tooltip: 'Upload Photos',
                                              disabled: _busyGalleryIds
                                                  .contains(gallery['id']),
                                              onTap: () =>
                                                  _uploadPhotos(gallery['id'])),
                                          AdminActionCircle(
                                              icon: Icons.delete_sweep_rounded,
                                              color: Colors.redAccent,
                                              tooltip: 'Delete Gallery',
                                              disabled: _busyGalleryIds
                                                  .contains(gallery['id']),
                                              onTap: () =>
                                                  _confirmDeleteGallery(
                                                      gallery['id'])),
                                        ],
                                      ),
                                    ),
                                ],
                              ),
                            Padding(
                              padding: const EdgeInsets.all(AppTheme.spaceL),
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Row(
                                    mainAxisAlignment:
                                        MainAxisAlignment.spaceBetween,
                                    children: [
                                      Expanded(
                                          child: Text(
                                              gallery['title']
                                                  .toString()
                                                  .toUpperCase(),
                                              style: Theme.of(context)
                                                  .textTheme
                                                  .titleSmall
                                                  ?.copyWith(
                                                      fontSize: 15,
                                                      fontWeight:
                                                          FontWeight.w900))),
                                      const SizedBox(width: AppTheme.spaceS),
                                      Text(
                                          AppUtils.formatDate(
                                            gallery['eventDate'],
                                            format: dateFormat.identifier,
                                          ),
                                          style: Theme.of(context)
                                              .textTheme
                                              .labelLarge),
                                    ],
                                  ),
                                  if (gallery['isFeatured'] == true) ...[
                                    const SizedBox(height: AppTheme.spaceS),
                                    Container(
                                      padding: const EdgeInsets.symmetric(
                                          horizontal: 10, vertical: 4),
                                      decoration: BoxDecoration(
                                          color: AppTheme.royalGold
                                              .withValues(alpha: 0.12),
                                          borderRadius:
                                              BorderRadius.circular(20),
                                          border: Border.all(
                                              color: AppTheme.royalGold
                                                  .withValues(alpha: 0.4))),
                                      child: const Text('★ FEATURED',
                                          style: TextStyle(
                                              color: AppTheme.royalGold,
                                              fontSize: 9,
                                              fontWeight: FontWeight.w900,
                                              letterSpacing: 0.8)),
                                    ),
                                  ],
                                  const SizedBox(height: AppTheme.spaceS),
                                  Text(
                                      gallery['description'] ??
                                          'No description available.',
                                      style: Theme.of(context)
                                          .textTheme
                                          .bodyMedium
                                          ?.copyWith(height: 1.5)),
                                  const SizedBox(height: AppTheme.spaceL),
                                  if (photos.length > 1) ...[
                                    Text('Photos',
                                        style: Theme.of(context)
                                            .textTheme
                                            .labelSmall
                                            ?.copyWith(
                                                color: AppTheme.royalGold
                                                    .withValues(alpha: 0.6),
                                                letterSpacing: 1.2)),
                                    const SizedBox(height: AppTheme.spaceM),
                                    SizedBox(
                                      height: 72,
                                      child: ListView.builder(
                                        scrollDirection: Axis.horizontal,
                                        itemCount: photos.length - 1,
                                        itemBuilder: (c, i) {
                                          final p = photos[i + 1];
                                          final fUrl =
                                              AppConfig.resolveImageUrl(
                                                  p['photoPath']);
                                          if (fUrl == null) {
                                            return const SizedBox();
                                          }
                                          return Padding(
                                            padding: const EdgeInsets.only(
                                                right: AppTheme.spaceS),
                                            child: GestureDetector(
                                              onTap: () => _showImagePreview(
                                                  context, fUrl),
                                              child: Container(
                                                decoration: BoxDecoration(
                                                    borderRadius:
                                                        BorderRadius.circular(
                                                            AppTheme.radiusS),
                                                    border: Border.all(
                                                        color: AppTheme
                                                            .glassBorder)),
                                                child: ClipRRect(
                                                  borderRadius:
                                                      BorderRadius.circular(
                                                          AppTheme.radiusS),
                                                  child: CustomNetworkImage(
                                                      // 98.3: the strip loads the small copy, the preview the full photo.
                                                      imageUrl: AppConfig
                                                              .resolveImageUrl(p[
                                                                  'thumbnailPath']) ??
                                                          fUrl,
                                                      width: 72,
                                                      height: 72,
                                                      fit: BoxFit.cover,
                                                      borderRadius: 0,
                                                      errorBuilder: (_) =>
                                                          const SizedBox(
                                                              width: 72,
                                                              child: Icon(
                                                                  Icons
                                                                      .broken_image_outlined,
                                                                  color: Colors
                                                                      .white10))),
                                                ),
                                              ),
                                            ),
                                          );
                                        },
                                      ),
                                    ),
                                  ],
                                ],
                              ),
                            ),
                          ],
                        ),
                      ),
                    );
                  },
                ));
              },
              loading: () => const Center(child: LogoSpinner(size: 120)),
              error: (e, s) => Center(
                  child: Text('Error: $e',
                      style: const TextStyle(color: Colors.redAccent))),
            ),
          ),
        ],
      ),
    );
  }
}
