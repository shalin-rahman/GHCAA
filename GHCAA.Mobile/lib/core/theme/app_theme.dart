import 'package:flutter/material.dart';
import '../config/org_config.dart';

class AppTheme {
  // Core Brand Palette - "Obsidian & Gold Leaf"
  static const Color obsidianBlack = Color(0xFF0B0E14);
  static const Color deepCharcoal = Color(0xFF161B22);
  static const Color royalGold = Color(0xFFD4AF37);
  static const Color brightGold = Color(0xFFFFD700);
  static const Color darkGold = Color(0xFF996515);
  
  static const Color textMain = Color(0xFFFFFFFF);
  static const Color textMuted = Color(0xFFA0AEC0);
  
  static const Color glassBorder = Color(0x33D4AF37); // Royal Gold with low opacity
  static const Color shadowColor = Color(0x66000000);

  // 30.31: mirrors web `--danger-color: #d63031` (styles.scss) used by `.btn-danger` /
  // destructive-action text — a neutral danger red distinct from the gold brand palette.
  static const Color dangerColor = Color(0xFFD63031);

  // 30.31: mirrors web's dark-theme `--border-color: rgba(255, 255, 255, 0.18)` (bumped up
  // from a dimmer hairline during the Work Package 30 remediation so form/card borders stay visible
  // on dark surfaces). This is a distinct, neutral-white token from `glassBorder` (which is
  // intentionally gold-tinted for the brand chrome) — use this where a plain, brighter
  // neutral border is called for instead of the gold accent border.
  static const Color borderColorBright = Color(0x2EFFFFFF); // ~18% white


  // Legacy Aliases for backward compatibility
  static const Color midnightBase = obsidianBlack;
  static const Color midnightSurface = deepCharcoal;
  static const Color daylightBase = Color(0xFFF5F5F5); 
  static const Color daylightSurface = Color(0xFFFFFFFF);
  
  static const Color adminMidnightBase = obsidianBlack; 
  static const Color adminMidnightSurface = deepCharcoal;
  static const Color adminDaylightSurface = Color(0xFFFFFFFF);

  static const Color textPrimaryDark = textMain;
  static const Color textSecondaryDark = textMuted;
  static const Color textSecondaryLight = Color(0xFF6C757D);

  static const Color royalGoldVibrant = brightGold;
 
  // Design Tokens - 8pt Grid System
  static const double spaceXS = 4.0;
  static const double spaceS = 8.0;
  static const double spaceM = 16.0;
  static const double spaceL = 24.0;
  static const double spaceXL = 32.0;
  static const double spaceXXL = 48.0;
  static const double spaceHUGE = 64.0;

  // Border Radius Tokens
  static const double radiusXS = 4.0;
  static const double radiusS = 8.0;
  static const double radiusM = 12.0;
  static const double radiusL = 16.0;
  static const double radiusXL = 24.0;

  // 30.31: sizing tokens mirrored from web styles.scss so Flutter chrome matches the same
  // touch-target/hit-area conventions established during the Work Package 30 remediation.
  /// Mirrors web `.icon-btn` (36x36px) — the canonical compact icon-button size.
  static const double iconButtonSize = 36.0;
  /// Mirrors web modal `.close-btn` (40x40px, circular).
  static const double closeButtonSize = 40.0;
  /// Mirrors web `--header-height: 4.5rem` (72px) — use as an AppBar `toolbarHeight` where a
  /// screen's app bar should visually align with the web header.
  static const double headerHeight = 72.0;
  /// Mirrors web `.action-group` gap (0.5rem) between adjacent inline action buttons.
  static const double actionGroupGap = spaceS;

  // 30.31: mirrors web `.empty-state.compact` (smaller padding/icon/text than the base
  // `.empty-state`) — used by `EmptyStateWidget(compact: true)` for inline/embedded empty
  // states (e.g. inside a card or list) where the full-size treatment is too large.
  static const double emptyStateCompactPadding = spaceL; // 1.5rem ~= 24px
  static const double emptyStateCompactIconSize = 32.0; // 2rem
  static const double emptyStateCompactGap = spaceS + spaceXS; // 0.75rem ~= 12px

  // Premium Gradients
  static const Gradient goldGradient = LinearGradient(
    colors: [royalGold, brightGold, royalGold],
    begin: Alignment.topLeft,
    end: Alignment.bottomRight,
  );

  static const Gradient darkSurfaceGradient = LinearGradient(
    colors: [deepCharcoal, obsidianBlack],
    begin: Alignment.topCenter,
    end: Alignment.bottomCenter,
  );

  static final ThemeData darkTheme = buildTheme(OrgConfig.offlineDefaults.branding);

  /// Legacy alias — the "Midnight Gold" branding name used in tests and docs.
  static ThemeData get midnightTheme => darkTheme;

  static final RegExp _hexDigits = RegExp(r'^[0-9a-fA-F]+$');

  /// Parses "#RGB", "#RRGGBB" or "#AARRGGBB", with or without the "#" and
  /// surrounding spaces. Anything else, null included, returns [fallback],
  /// so a malformed tenant value never crashes theme construction.
  static Color parseHexColor(String? hex, Color fallback) =>
      tryParseHexColor(hex) ?? fallback;

  /// Same forms as [parseHexColor], but returns null when [hex] is not one.
  static Color? tryParseHexColor(String? hex) {
    if (hex == null) return null;
    var value = hex.trim();
    if (value.startsWith('#')) value = value.substring(1);
    if (!_hexDigits.hasMatch(value)) return null;
    if (value.length == 3) {
      value = value.split('').map((c) => '$c$c').join();
    }
    if (value.length == 6) value = 'FF$value';
    if (value.length != 8) return null;
    return Color(int.parse(value, radix: 16));
  }

  // 62.30: only hit if branding.primaryColor/accentColor fails hex parsing —
  // OrgConfig.offlineDefaults already supplies neutral hex strings, so this is
  // a last-resort guard. Falls back to that same neutral pair instead of the
  // app's own gold/obsidian palette, so a malformed tenant color never reads
  // as this app's brand.
  static const Color defaultProfilePrimary = Color(0xFF121212);
  static const Color defaultProfileAccent = Color(0xFF2F6F4F);

  /// WCAG AA minimum for normal-size text.
  static const double minTextContrast = 4.5;

  /// Label color for text on [background]. Keeps [obsidianBlack] whenever it
  /// passes, so the gold accent looks the same, and otherwise picks whichever
  /// of black or white reads better. Dark accents such as the offline
  /// fallback get white labels.
  static Color readableTextOn(Color background) {
    if (contrastRatio(obsidianBlack, background) >= minTextContrast) {
      return obsidianBlack;
    }
    return contrastRatio(Colors.white, background) >=
            contrastRatio(obsidianBlack, background)
        ? Colors.white
        : obsidianBlack;
  }

  static double contrastRatio(Color a, Color b) {
    final la = a.computeLuminance();
    final lb = b.computeLuminance();
    final lighter = la > lb ? la : lb;
    final darker = la > lb ? lb : la;
    return (lighter + 0.05) / (darker + 0.05);
  }

  /// [color] when it reads on [deepCharcoal], otherwise [fallback] lightened
  /// until it does. The theme is dark only and the usual brand primary is near
  /// black, which would hide text buttons, icons and focus borders.
  static Color readableOnDark(Color color, Color fallback) {
    bool reads(Color c) => contrastRatio(c, deepCharcoal) >= minTextContrast;
    if (reads(color)) return color;
    var lifted = fallback;
    for (var step = 1; step <= 10 && !reads(lifted); step++) {
      lifted = Color.lerp(fallback, Colors.white, step / 10)!;
    }
    return lifted;
  }

  /// Builds the app [ThemeData] from tenant [OrgBranding], so white-labeled
  /// orgs get their configured primary/accent colors applied to
  /// theme-driven surfaces (buttons, app bar, inputs, color scheme).
  static ThemeData buildTheme(OrgBranding branding) {
    final brandPrimary =
        parseHexColor(branding.primaryColor, defaultProfilePrimary);
    final secondary = parseHexColor(branding.accentColor, defaultProfileAccent);
    final primary = readableOnDark(brandPrimary, secondary);

    return ThemeData(
      useMaterial3: true,
      brightness: Brightness.dark,
      scaffoldBackgroundColor: obsidianBlack,
      dividerTheme: const DividerThemeData(color: glassBorder, thickness: 1),
      cardTheme: CardThemeData(
        color: deepCharcoal,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(radiusL),
          side: const BorderSide(color: glassBorder, width: 1),
        ),
        margin: const EdgeInsets.symmetric(vertical: spaceS, horizontal: spaceM),
      ),
      appBarTheme: AppBarTheme(
        backgroundColor: Colors.transparent,
        elevation: 0,
        centerTitle: true,
        titleTextStyle: TextStyle(
          fontFamily: 'Outfit',
          fontSize: 18,
          fontWeight: FontWeight.w800,
          color: secondary,
          letterSpacing: 1.2,
        ),
        iconTheme: IconThemeData(color: primary),
      ),
      colorScheme: ColorScheme.dark(
        primary: primary,
        onPrimary: readableTextOn(primary),
        secondary: secondary,
        onSecondary: readableTextOn(secondary),
        surface: deepCharcoal,
        onSurface: textMain,
        surfaceContainerHighest: const Color(0xFF161616),
        outline: glassBorder,
        // 30.31: mirrors web `--danger-color` so Material's built-in error affordances
        // (e.g. default error text/icon colors) match the web `.btn-danger` red.
        error: dangerColor,
      ),
      textTheme: TextTheme(
        displayLarge: const TextStyle(
          fontFamily: 'Outfit',
          fontWeight: FontWeight.w800,
          color: textMain,
          letterSpacing: -0.02,
          fontSize: 32,
        ),
        headlineMedium: TextStyle(
          fontFamily: 'Outfit',
          fontWeight: FontWeight.w700,
          color: secondary,
          fontSize: 24,
        ),
        titleLarge: const TextStyle(
          fontFamily: 'Outfit',
          fontWeight: FontWeight.w600,
          color: textMain,
          fontSize: 18,
        ),
        bodyLarge: const TextStyle(
          fontFamily: 'Outfit',
          color: textMain,
          fontSize: 16,
        ),
        bodyMedium: const TextStyle(
          fontFamily: 'Outfit',
          color: textMuted,
          fontSize: 14,
        ),
        labelLarge: TextStyle(
          fontFamily: 'Outfit',
          fontWeight: FontWeight.w800,
          color: primary,
          fontSize: 12,
          letterSpacing: 1.2,
        ),
      ),
      elevatedButtonTheme: ElevatedButtonThemeData(
        style: ElevatedButton.styleFrom(
          // Interactive buttons use the gold accent (visible against the dark
          // obsidian surfaces, with dark foreground text).
          backgroundColor: secondary,
          foregroundColor: readableTextOn(secondary),
          textStyle: const TextStyle(
            fontFamily: 'Outfit',
            fontWeight: FontWeight.w800,
            letterSpacing: 1.2,
          ),
          padding: const EdgeInsets.symmetric(vertical: spaceM + 2, horizontal: spaceXL),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radiusM),
          ),
          elevation: 12,
          shadowColor: brandPrimary.withValues(alpha: 0.5),
        ),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: deepCharcoal,
        // Always float the label above the border so it never sits on top of
        // the entered text/prefix icon — `auto` centered it inside the field
        // outline whenever the field was unfocused and empty.
        floatingLabelBehavior: FloatingLabelBehavior.always,
        labelStyle: const TextStyle(color: textMuted, fontFamily: 'Outfit'),
        floatingLabelStyle: const TextStyle(color: royalGold, fontFamily: 'Outfit', fontWeight: FontWeight.w700),
        hintStyle: const TextStyle(color: Colors.white24, fontFamily: 'Outfit'),
        contentPadding: const EdgeInsets.symmetric(horizontal: spaceM, vertical: spaceM + 4),
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusM),
          borderSide: const BorderSide(color: glassBorder),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusM),
          borderSide: const BorderSide(color: glassBorder),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusM),
          borderSide: BorderSide(color: primary, width: 2),
        ),
        errorBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(radiusM),
          // Use the central danger token (mirrors web `--danger-color`, already
          // wired into colorScheme.error above) instead of the raw Material
          // `Colors.redAccent`, so this stays in sync if the danger color ever
          // changes.
          borderSide: const BorderSide(color: dangerColor),
        ),
      ),
    );
  }
}
