# Pixel VFX tools: checked 2026-10-18

> 开发记录署名：Shen Hanyang

Read-only network research. No software installed and no Unity project files changed.

## Recommendation for this project

Use an offline authoring tool to export PNG sprite sheets, then feed the existing SpriteRenderer/pool playback. Author at the intended pixel dimensions, quantize to the selected finite palette, force alpha to 0/255, use 48 pixels per unit, Point filtering, no mipmaps, and uncompressed texture import. Keep anchors and sheet bounds fixed. Use authored frames for shape changes; shader glow, smooth opacity fades and continuous arbitrary scaling do not enforce the requested pixel-art constraints.

Pixel Composer best matches the immediate pixel-art authoring task. Effekseer is a viable free authoring alternative if its output is rendered to 2D frames and cleaned to the same palette/alpha rules. Native Unity runtime integrations offer live particle behavior but introduce render-pipeline and platform work that is unnecessary for these bounded flipbook effects. None of these tools automatically guarantees a 48 PPU, binary-alpha, palette-limited result.

## Verified candidates

### Pixel Composer

- Actual repository: https://github.com/Ttanasart-pt/Pixel-Composer
- Code license: MIT, copyright 2023 Tanasart. https://raw.githubusercontent.com/Ttanasart-pt/Pixel-Composer/main/LICENSE
- MakhamDev is the itch author; `makham/Pixel-Composer` is not the repository identified by the official project links.
- Official binary distribution: https://makham.itch.io/pixel-composer — page currently lists USD 15 minimum, demo, and Windows/macOS/Linux builds. Price is a live storefront observation, not a permanent quote.
- Repository README requires GameMaker IDE 2024.11.0.179/runtime 2024.11.0.227 to build. Optional paid Apollo extension is used by Lua nodes. GitHub latest-release API returns tag 1.21.0 with no binary assets and the body “This release is for tracking only, no binary provided.” Do not describe the source repository as a ready-to-run free installer.
- Export documentation explicitly supports animated PNG image output. Coloring documentation includes Posterize with an explicit output palette and Dither nodes.
- Export docs: https://pixel-composer-doc.readthedocs.io/en/latest/Node_ref/Import-Export%20Image(s)/
- Palette docs: https://pixel-composer-doc.readthedocs.io/en/latest/Node_ref/Coloring/

### Effekseer

- Main tool and Unity integration: https://github.com/effekseer/Effekseer and https://github.com/effekseer/EffekseerForUnity
- Both repositories use MIT licenses. Main license: https://raw.githubusercontent.com/effekseer/Effekseer/master/LICENSE
- Official tool site says free/open-source and can export effects as 2D animations or 3D effects: https://effekseer.github.io/en/
- Unity runtime is a native C++ plugin. Runtime effects need render-pipeline integration; offline 2D frames do not.
- Development repository package is currently 1.80.7. Its URP feature source has `RecordRenderGraph` and excludes the old `Execute` override under `UNITY_6000_5_OR_NEWER`.
- Development URP source: https://github.com/effekseer/EffekseerForUnity/blob/master/Dev/Plugin/Assets/Effekseer/External/URP/EffekseerURPRenderPassFeature.cs
- Important release mismatch: README recommends the UPM URL from `EffekseerForUnity_Release`. That repository currently declares 1.80.5 and its URP feature still unconditionally overrides `Execute`; it lacks the newer 6000.5 guard. Therefore the recommended UPM URL was not established as compatible with this project's 6000.6/URP17.6. No actual plugin compilation or Renderer2D testing performed.
- Release package/source: https://github.com/effekseer/EffekseerForUnity_Release/tree/main/Assets/Effekseer

### Pixelpart

- Official Unity plugin: https://github.com/soeren-m/pixelpart-plugin-unity
- Plugin code is MIT, copyright 2022-2026 Sören Möllers: https://raw.githubusercontent.com/soeren-m/pixelpart-plugin-unity/master/LICENSE
- This is the runtime integration, not an MIT license for the desktop editor. Official pricing page currently lists a free demo and USD 24.99 one-time Professional edition with unrestricted export, subject to region/currency: https://pixelpart.net/pricing/
- Official site explicitly lists sprite-sheet, image-sequence and video export: https://pixelpart.net/
- README describes importing `.ppfx` and using a Pixelpart Effect component. Core package is `net.pixelpart.core`; URP requires `net.pixelpart.urp`, HDRP requires `net.pixelpart.hdrp`.
- Plugin package version currently 1.10.0, minimum Unity 2021.3. Official URP sample is still Unity 2021.3.45f1 with URP 12.1.15. This is not direct evidence of working with Unity 6000.6/URP17.6/Renderer2D.

## Existing project facts checked

- `ProjectSettings/ProjectVersion.txt`: Unity 6000.6.2f1.
- `Packages/manifest.json`: Universal RP 17.6.0.
- `Assets/Settings/Renderer2D.asset`: Renderer2D, empty renderer feature list.

MIT notices apply when distributing the respective software/code. Third-party example textures/assets and paid editor binaries should not be treated as automatically covered by a repository's source-code license.
