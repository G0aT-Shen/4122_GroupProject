# Canvas fonts

开发记录署名：Shen Hanyang · 2026-10-20

- `WhisperSerif.otf` is the unmodified **Source Han Serif SC Regular** font from Adobe's Source Han Serif project. Only the on-disk filename has changed; its internal family and copyright names are retained.
- Downloaded on 2026-10-20 from https://raw.githubusercontent.com/adobe-fonts/source-han-serif/release/OTF/SimplifiedChinese/SourceHanSerifSC-Regular.otf
- Upstream project: https://github.com/adobe-fonts/source-han-serif
- SHA-256: `78aa7a328fd974df2d688c8a9fd74a33d8334dfa84ab24d9d11efb2ffc464117`
- License: SIL Open Font License 1.1. The full upstream copyright and license are in `SourceHanSerif-OFL.txt`. The font may be redistributed with the game under that license.
- The existing `../WhisperSans.otf` and `../OFL.txt` remain the body font and its license.

`Whisper.Editor.CanvasTypographyBuilder.Build()` imports TMP Essentials if needed and builds a static primary SDF font from the project's text. Both primary and fallback use a 48-point sample with 5-pixel padding, scale 1, and bilinear sampling. The primary uses a single 2048 or 4096 atlas; each dynamic fallback uses 1024 atlases and clears dynamic data before builds. Future text can use the fallback immediately; rerun the builder to include it in the baked primary.

Resource keys:

- `UI/Fonts/WhisperSans SDF` — body, controls, numbers.
- `UI/Fonts/WhisperSerif SDF` — deity names and headings.
- `UI/Fonts/WhisperSans Fallback SDF` and `UI/Fonts/WhisperSerif Fallback SDF` — same-source dynamic fallback assets.
