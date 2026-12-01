# Armalv Localization

Lightweight, **CSV-based** localization for Unity. No addressables, no custom binary database, no
editor setup wizard - a plain file you can diff in git and hand to a translator, one component on a
label, and a live language switch at runtime.

---

## Features

- **Plain CSV** source of truth - one row per key, one column per locale.
- **One component**, `LocalizedText`, for TextMeshPro **and** legacy uGUI `Text`.
- `LocalizedSprite` and `LocalizedAudio` for per-locale images and clips.
- **Live locale switching** - `SetLocale("lv")` updates everything, no scene reload.
- **Named placeholders** - `"Hello, {name}!"`.
- **CLDR pluralization** - `key#one` / `key#other` …, including Latvian's `zero` form.
- **Fallback chain** - active locale → default locale → configurable missing-key display.
- **Excel (.xlsx) authoring** - organize translations across tabs; each tab becomes a CSV and
  auto-syncs when you save the workbook (editor only, no runtime dependency).
- **Flexible columns** - map headers like `lan_english` / `lan_latvian` to locale codes.
- Remembers the player's chosen language via `PlayerPrefs`.
- Configured entirely through one `ScriptableObject`, so it is reusable and reskinnable across projects.

## Requirements

- Unity **6000.3** (6.3 LTS) or newer.
- TextMeshPro - bundled with `com.unity.ugui` 2.0 in Unity 6, so no separate install.

---

## Installation

### A) Unity Package Manager - Git URL (recommended)

`Window → Package Manager → + → Install package from git URL…` and paste the repo URL. The package is
at the repo root, so **no `?path=` is needed**:

```
https://github.com/ArmaLv/Localization.git
```

To pin a version, append a tag: `https://github.com/ArmaLv/Localization.git#v0.1.0`.

### B) Manual

Download or clone the repo and copy its contents into a folder under your project's `Assets`
(e.g. `Assets/Localization/`), or import a released `.unitypackage`.

---

## Setup

<details>
<summary><b>CSV setup (5 steps)</b></summary>

1. **Add a translations CSV.** Copy `Samples/strings.csv` into your project (e.g.
   `Assets/Localization/strings.csv`) and edit it, or make your own. The first row is a header:
   `key,en,lv,ru` - the first column is the key, the rest are locale codes.

2. **Create the settings asset.** `Assets → Create → Localization → Settings`. Name it
   **`ArmalvLocalizationSettings`** and place it in a **`Resources`** folder (e.g.
   `Assets/Resources/LocalizationSettings.asset`) so it loads automatically. *(Prefer explicit
   control? Skip Resources and call `LocalizationManager.Initialize(settings)` yourself.)*

3. **Fill in the asset:**
   - **Locales** - add an entry per language (`Code` = `en`, `lv`, …; `Display Name` optional).
   - **Default Locale Code** - the startup + fallback language (e.g. `en`).
   - **Csv Sources** - drag your CSV file(s) in.
   - **Missing Key Display** - `KeyInBrackets` shows `[menu.play]` so gaps are obvious in-editor.

4. **Localize a label.** On a `TextMeshPro - Text` (or uGUI `Text`) object, add **Localized Text**
   (`Add Component → Localization → Localized Text`) and set **Key** to a key from your CSV.

5. **Switch language at runtime:**
   ```csharp
   Armalv.Localization.LocalizationManager.SetLocale("lv");
   ```
   Every `Localized*` component refreshes instantly.

</details>

<details>
<summary><b>Excel setup (tabs)</b></summary>

1. **Add your workbook.** Put a `.xlsx` anywhere in the project (e.g.
   `Assets/Localization/Localization.xlsx`). Each **tab** is a group of keys; every tab shares the same
   columns (`key` + one per language). See [EXCEL format](#excel-format).

2. **Open Setup.** `Window → Localization → Setup`, set **Source** to **Excel (.xlsx)**, and assign the
   workbook. Set the **Output Folder** for the generated CSVs if you don't want them beside the xlsx.

3. **Map the columns.** Click **Read Columns** (or **Auto-detect Prefix** for a `lan_` style prefix),
   check each column's **locale code** and **display name**, and pick the **Default language**.

4. **Apply.** Each tab is exported to its own CSV and linked as a source. From then on, **saving the
   workbook auto-regenerates the CSVs** - you only ever edit the `.xlsx`.

5. **Localize + switch.** Same as CSV: add **Localized Text**, set its **Key**, and call
   `Armalv.Localization.LocalizationManager.SetLocale("lv")`.

> The settings asset must be in a **`Resources`** folder for runtime auto-load, or initialized by a
> **Localization Bootstrap** component in your scene.

</details>

---

## In-scene setup

A no-code walkthrough - e.g. in `Assets/Scenes/SampleScene.unity`.

**A localized label**
1. `GameObject → UI → Text - TextMeshPro` (import *TMP Essentials* if Unity prompts). This adds a Canvas + a label.
2. Select the label → `Add Component → Localization → Localized Text`.
3. Set **Key** to a key from your CSV (e.g. `menu.play`). The label shows the translation right away (edit-mode preview).

**A language picker (no code)**
1. `GameObject → UI → Dropdown - TextMeshPro`.
2. Select it → `Add Component → Localization → Locale Dropdown`.
3. Press **Play** - the dropdown lists your locales by display name; picking one switches every `Localized*` component live.

**A localized image / sound**
- `Localized Sprite` on an object with an `Image` or `SpriteRenderer`, then one entry per locale (code + sprite).
- `Localized Audio` on an `AudioSource`, then one clip per locale.

**Switch from a button or your own code**
```csharp
public void OnLatvian() => Armalv.Localization.LocalizationManager.SetLocale("lv");
```
Wire that to a Button's *OnClick*, or call it from anywhere.

**Dynamic text (names, counts)**
```csharp
label.GetComponent<LocalizedText>().SetArgs(("name", playerName)); // "Hello, {name}!"
label.GetComponent<LocalizedText>().SetCount(appleCount);          // plural, uses {count}
```

> **Troubleshooting:** a label showing `[menu.play]` means the key is missing from the CSV, or the
> settings asset isn't in a `Resources` folder (so nothing loaded). Live preview in the Scene view
> requires the settings asset to be under `Resources`.

---

## CSV format

```csv
key,en,lv,ru
# lines whose key starts with # are comments
menu.play,Play,Spēlēt,Играть
greeting,"Hello, {name}!","Sveiks, {name}!","Привет, {name}!"
```

- Quote fields that contain commas, quotes, or line breaks (`"She said ""hi"""`).
- An **empty cell means "no translation"** (treated as missing → falls back), not an empty string.
- Blank rows and `#`-prefixed keys are ignored.
- Files are UTF-8; include the characters your fonts actually contain (see Limitations).

**Custom column names.** Columns don't have to be bare locale codes. If yours look like `lan_english`,
`lan_latvian`, `lan_estonian`, run `Window → Localization → Setup` to map each column to a
locale code - or set a **Column Prefix** (e.g. `lan_`) and per-column **Column Mappings** on the
settings asset directly. The core resolves each header to its locale code (so plural rules and locale
logic still key off real codes like `lv`) when loading.

## EXCEL format

Author translations in one `.xlsx` instead of juggling separate CSV files. Each **tab (sheet)** holds
a group of keys (e.g. `Menu`, `Conversation`) - purely for organization; at load every tab is merged.

Every tab uses the same layout: column **A** is `key`, and each following column is a language. Column
names can be anything you map in Setup (e.g. `lan_english`, `lan_latvian`):

| key | lan_english | lan_latvian |
|---|---|---|
| menu.play | Play | Spēlēt |
| greeting | Hello, {name}! | Sveiks, {name}! |
| apples#one | {count} apple | {count} ābols |
| apples#other | {count} apples | {count} ābolu |

- Keep the **same language columns on every tab**.
- An **empty cell means "no translation"** (falls back); a key starting with `#` is a comment row -
  the same rules as the [CSV format](#csv-format) above.
- Plurals are `key#category` rows - see [Pluralization](#pluralization).
- You don't need to quote anything in Excel; the exporter handles commas, quotes, and line breaks when
  it writes the CSVs.

**Import:** `Window → Localization → Setup`, set **Source** to **Excel (.xlsx)**, pick the workbook,
**Read Columns**, map the languages, pick the default, and **Apply**. Each tab is exported to its own
CSV and the whole set is linked as the sources. After that, **saving the workbook auto-regenerates the
CSVs** - you only ever edit the `.xlsx`.

---

## Scripting API

```csharp
using Armalv.Localization;

string title = LocalizationManager.Get("menu.title");
string hi    = LocalizationManager.Get("greeting", ("name", playerName));   // named placeholders
string n     = LocalizationManager.GetPlural("apples", count);              // pluralization

LocalizationManager.SetLocale("lv");
string cur   = LocalizationManager.CurrentLocale;          // "lv"
bool exists  = LocalizationManager.HasKey("menu.play");

LocalizationManager.OnLocaleChanged += () => { /* refresh custom UI */ };
```

### Language dropdown example

```csharp
using Armalv.Localization;
using UnityEngine;

public class LanguageSwitcher : MonoBehaviour
{
    public void Set(string localeCode) => LocalizationManager.SetLocale(localeCode);

    void Start()
    {
        foreach (var locale in LocalizationManager.AvailableLocales)
            Debug.Log($"{locale.Code} - {locale.DisplayName}");
    }
}
```

---

## Pluralization

Give a key one row per plural **category**, suffixed with `#`:

```csv
key,en,lv
apples#zero,,{count} ābolu
apples#one,{count} apple,{count} ābols
apples#other,{count} apples,{count} ābolu
```

```csharp
LocalizationManager.GetPlural("apples", 1);   // en → "1 apple"   | lv → "1 ābols"
LocalizationManager.GetPlural("apples", 5);   // en → "5 apples"  | lv → "5 ābolu"
LocalizationManager.GetPlural("apples", 0);   //                  | lv → "0 ābolu" (zero form)
```

`{count}` is always available. The right category is chosen by the **active locale's** CLDR rule;
if that category is absent, resolution falls back to `#other`, then the bare key. For a count label
that updates live, enable **Plural** on `LocalizedText` and call `SetCount(n)`.

**Categories:** `zero one two few many other`. Built-in rule families:

| Family | Languages | Categories used |
|---|---|---|
| Default | en, de, es, it, nl, sv, … | one, other |
| Latvian | lv | zero, one, other |
| East-Slavic | ru, uk, be | one, few, many |
| West-Slavic | pl; cs, sk | one, few, many / one, few, other |
| French-like | fr, pt | one (0-1), other |
| No plural | ja, zh, ko, vi, th, id, ms | other |

Add more in `PluralRules.GetCategory`.

---

## Components

| Component | Target | Does |
|---|---|---|
| `LocalizedText` | `TMP_Text` or uGUI `Text` on the same object | Sets the label from a key; supports placeholders (`SetArgs`) and plurals (`SetCount`). |
| `LocalizedSprite` | `Image` or `SpriteRenderer` | Swaps a per-locale sprite. |
| `LocalizedAudio` | `AudioSource` | Swaps a per-locale clip (optional replay). |
| `LocaleDropdown` | `TMP_Dropdown` | Fills a dropdown with the available locales and switches language on select. |
| `LocalizationBootstrap` | scene object | Initializes the manager from an assigned settings asset - an alternative to Resources auto-load. |

All refresh on enable and on every locale change. `LocalizedSprite`/`LocalizedAudio` resolve
**current locale → default locale → first entry**.

---

## Editor tools

- **Localization Setup** - `Window → Localization → Setup`. Pick a source - a single **CSV**, or an
  **Excel (.xlsx)** workbook whose tabs (e.g. `convo`, `technicals`, `other`) each become a CSV - map
  every language column to a locale code (with **Auto-detect Prefix** for a `lan_` style prefix), pick
  the default language, and **Apply**. With Excel, saving the workbook auto-syncs the CSVs.
- **Localization Table** - `Window → Localization → Table`. A grid of every key × locale: edit inline,
  missing cells highlighted, filter by search or **Missing only**, add/remove keys and languages, then
  **Save** writes back to the CSV and refreshes live previews.
- **Key picker** - the `Localized Text` inspector offers a key dropdown (grouped by `.`), warns on
  unknown keys, and previews the default-locale value. You can still type a key by hand.

---

## Limitations

- **LTR only.** No Arabic/Hebrew shaping or bidi reordering yet.
- **Font glyph coverage is yours to supply.** A translation only renders if your TMP font asset
  contains those glyphs - add the characters (and a fallback font for CJK) to your font asset.
- Placeholder numbers format with the **invariant** culture (deterministic); locale-aware number/date
  formatting is planned.

---

## Changelog & Planned

See [CHANGELOG.md](CHANGELOG.md) for **Changes**
**AND**
See [CHANGELOG.md](CHANGELOG.md) for **Planned**
```
Note: Planned will be under a version number that isn't out and may change also. It will not have date that is set in stone also. So it will be heavily subjected to change.
```

---

## License & author

MIT
Author: **Armalv** · aarmandsaa@gmail.com
