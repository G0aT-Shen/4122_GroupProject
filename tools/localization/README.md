# Localization checks

> 开发记录署名：Shen Hanyang

The runtime dictionaries in `Assets/_Project/Resources/Localization/` are the translation authority. Edit their source/text pairs directly. The Chinese source keys, IDs and original dialogue catalogs remain unchanged.

- `py -3 -X utf8 tools/localization/extract_ui_sources.py` refreshes the C# literal inventory, including interpolation expressions and file locations. This is an audit input, not a generator that overwrites translations.
- `py -3 -X utf8 tools/localization/scan_ui_data.py` lists room names and home interaction text from gameplay JSON.
- `py -3 -X utf8 tools/localization/audit_tables.py` checks duplicate conflicts, untranslated targets and placeholder parity.
- `audit_composed_ui.py` is an offline diagnostic approximation of the display translator, useful for inspecting composed examples. Unity's `LocalizationCompositionTests` are the authoritative behavior checks.

The UI dictionary includes full templates and individual lines for combined HUD, shrine, surgery and route text. Keep leading/trailing spaces and line breaks when they delimit a composed string. Use the existing GDD English names: Whisper of the Drowned Port; The Kindled Sun; The Muted Night; The Devouring Maw; The Drowned Bishop; Nate Ward / Nathaniel Elias Ward.
