# Changelog

All notable changes to this package are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.0.1] - 2026-..-..

### Planned
- Rework Plural: Currently plural works, but was made based on English plural word types, so languages that have multiple plurals will translate badly.

## [0.1.0] - 2026-12-01

### Added
- CSV-based localization core: `LocalizationManager` with `Get`, named `{placeholders}`, `GetPlural`,
  live `SetLocale` + `OnLocaleChanged`, default-locale fallback, and a remembered selection.
- CLDR pluralization (`PluralRules`): Latvian (incl. `zero`), East-Slavic, West-Slavic, French-like,
  no-plural (CJK), and a one/other default; `key#category` convention.
- Components: `LocalizedText` (TMP + uGUI, placeholders & plurals), `LocalizedSprite`,
  `LocalizedAudio`, `LocaleDropdown`, and `LocalizationBootstrap`.
- CSV column mapping: `lan_english`-style headers map to locale codes via a column prefix and
  per-column mappings, so plural rules key off real codes (`en`, `lv`, …).
- Excel (.xlsx) source: each tab is exported to its own CSV and auto-synced when the workbook is
  saved, using a dependency-free reader (no runtime dependency).
- Editor tooling: unified **Localization Setup** window (CSV or Excel source + column mapping +
  default language), **Localization Table** grid editor (missing-cell highlighting, search,
  add/remove keys and languages), and a key-picker inspector for `LocalizedText`.
- Editor icons for the five components and the settings asset.
- UPM package manifest, README, and `.gitignore`.

### Known limitations
- LTR languages only; right-to-left (Arabic/Hebrew) shaping is not handled.
- Font glyph coverage is the project's responsibility - missing glyphs fall back to TMP sub-meshes.
- Placeholder numbers use the invariant culture; locale-aware number/date formatting is planned.

[0.1.0]: https://github.com/ArmaLv/Localization/releases/tag/v0.1.0 (Guessing)
