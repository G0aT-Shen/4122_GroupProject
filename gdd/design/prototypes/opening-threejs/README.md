# Whisper of the Drowned Port · Prologue Animatic

2026-11-19: This page documents the earlier silent Three.js animatic and its production inputs. The finished film with recorded audio is now integrated into the game; see the [final edit](exports/final-opening-20261119/README.md) and [per-save opening flow](../../../../docs/development/opening-game-integration-2026-11-19.md). The requirements below describe the animatic, not the finished in-game soundtrack.

> Development credit: Shen Hanyang · v0.3 · 126 seconds

[Open the complete sample](http://127.0.0.1:4178/). Play, pause, scrub, jump between shots, change speed, or use fullscreen. Space toggles playback; arrow keys seek five seconds; F toggles fullscreen.

If the server has stopped, run `node serve.cjs` in this directory. Three.js r184, fonts and textures are bundled locally. No CDN, install or build step is required. The server binds only to 127.0.0.1.

## Current requirements

- **Shots 01, 02 and 03 have passed; Shot 12 is current.** The [Shot 12 handoff](exports/shot-12/README.md) provides a ten-second clean reference and a local ending with the exact English film title, alongside the concise Chinese prompt, numbered references and separate bracketed English narration. The earlier [11A–11D exports](exports/shot-11ABCD/) remain four independent home-tour clips. The [approved Shot 01 reference](art-direction/approved/shot-01-approved-reference.png) establishes the film style; the accepted Shot 03 desk establishes material and lighting continuity for the study inserts.
- Preserve that appearance across shots using the [reusable style block](art-direction/film-style-prompt.txt) and the approved image. Existing official portraits control character identity. The earlier Shot 01 v2 prompt and rejected run remain historical references; The user has accepted Shot 03's local-rendered content; the current revision improves the wooden tabletop.
- **Generation prompts use concise Chinese**, per the user's latest instruction. Define the role of each reference video/image, then describe concrete scene contents, character/environment motion and camera motion. Avoid lengthy abstract style blocks and unnecessary multi-stage instructions. The reference video supplies staging/movement, the approved image supplies appearance, and the official portrait supplies identity. This authoring-language preference does not change the English-only picture and narration requirements.
- The animatic is **English only**. Narration, titles, controls, paper props and signs use English; there is no language switch or Chinese playback version.
- **Only written paper props use fountain-pen handwriting:** letters, journal pages, handwritten record entries and sketch annotations. Narration and titles use conventional serif type; controls use conventional sans serif type; signs use conventional print. This is the user’s latest clarification and supersedes the earlier all-handwritten trial.
- Narration is enclosed in `[]`. The sample contains no voice, music, sound effects or audio loading.
- [Combined English narration and SRT](exports/subtitles/README.md) collect thirteen narrated shots into fourteen cues on the original 126-second timeline, including the planned Shot 06 and Shot 11E timings. Retain the bracketed wording and conform timecodes to the final edit if clip lengths change.
- Shot 09 shows an enormous blurred fish-shaped shadow passing underwater. No eyes, scales or complete creature reveal.
- After shot 11: 11A home overview, 11B Husk and the surgery, 11C Raven and the ferry, 11D the curtained shrines, 11E the study and furniture, then original shot 12.
- Shrine narration is exactly **[I don’t know what this is.]** No explanation of its identity, gods or mechanics.
- Existing official portraits are used for Nate, Husk and Raven. All 49 home layers and NPC sprites follow the original layout. Characters are layered portraits, not finished skeletal performances.

## Assets and type

| Content | Original game source |
| --- | --- |
| Nate | `Assets/_Project/Resources/UI/Dialogue/player-portrait.png` |
| Husk | `Assets/_Project/Resources/UI/Npcs/doctor-portrait.png` |
| Raven | `Assets/_Project/Resources/UI/Npcs/ferryman-portrait.png` |
| Home, furniture, shrines and pier | `Assets/_Project/Resources/Home/layers/`, 49 layers |
| NPC sprites and placement | `Assets/_Project/Resources/Home/npcs/`, `layout.json` |

[sources.json](assets/sources.json) records original paths and SHA-256 hashes for 56 copied files. Original metadata is preserved and is not rendered as interface text. Low-resolution furniture keeps its original detail. No portrait is mirrored or replaced with a generated character.

Paper handwriting uses [Marck Script](https://github.com/google/fonts/tree/main/ofl/marckscript), bundled as `assets/fonts/MarckScript-Regular.ttf`, with its [SIL OFL licence](assets/fonts/OFL-MarckScript.txt). The font is loaded before paper textures are generated. Display text uses Georgia and system sans serif fonts.

Three.js 0.184.0 ships under the [MIT licence](vendor/LICENSE-three.txt). `main.js` owns the timeline and playback, `art.js` draws paper and environmental textures, and `home-tour.js` reconstructs the original home layers.

## Verification and scope

The earlier visual version was checked shot by shot, with a 120-second continuous run before shrine insertion and a final 126-second tail run through the end card. The English entry page, handwritten paper, two-line narration, Husk introduction, shrine line and final title were checked in the browser. Screen text uses conventional type and paper textures show the pen hand. No Chinese remains in the runtime copy source or page text. JavaScript syntax checks pass and the browser reports no errors or warnings. The full English revision has not been replayed continuously from start to finish.

Review screenshots are in `review/`: `english-start.jpg`, `english-letter.jpg`, `english-shrine.jpg` and `english-title.jpg` show this version. Older screenshots describe earlier iterations and may contain superseded text or styling.

The sample is for reviewing composition, atmosphere, narrative and pacing. It is not a final character animation or Unity integration. Visual taste and reading pace still require the user’s viewing judgement.

The production use is a **blockout reference for video-model refinement**. The approved image establishes appearance and official portraits establish identity; blockouts provide staging and motion intent. An earlier supplied video was reviewed and the user subsequently approved Shot 01's result and method. The simple geometric renderer does not establish final material quality or natural character performance. This workspace prepares the external-model handoffs; it does not contain a generated finished Shot 02.

## Shot 01 handoff

The user chose to proceed in storyboard order, starting with Shot 01. The [isolated video and prompt package](exports/shot-01/README.md) contains a clean 6-second, 1280 x 720 (720p), 30 fps H.264 MP4, the English refinement prompt, optional exclusions, and exact sample frames. The MP4 has no audio, interface, text overlays, letterbox bars or transition into Shot 02. All 180 frames decode successfully; first, middle and final frames have been inspected. This is a blockout export, not a video-model-generated result.

`export-server.cjs` provides a local, explicit frame-export action at port 4179. `shot-export.js` displays its controls only with `?export=01`. `encode-shot-01.py --ffmpeg PATH_TO_FFMPEG` encodes and checks those frames; it removes only the 180 known temporary PNGs after success. The preview for the isolated handoff is `http://127.0.0.1:4179/exports/shot-01/`.

## Shot 02 handoff

The [Shot 02 package](exports/shot-02/README.md) contains the isolated eight-second 720p blockout, approved Shot 01 style image, original Nate identity image, the current concise Chinese generation prompt and the bracketed English subtitle/SRT. The video supplies staging/movement, the approved image supplies appearance and Nate's portrait supplies identity. Earlier English prompts remain optional historical files. The full 240-frame MP4 decode passes, and first/middle/last decoded frames were inspected.

The frame exporter supports `?export=02&t=6` as well as the original `?export=01`. Shot 02 renders directly at 1280 × 720; Shot 01's existing full-HD export profile is retained. `encode-shot.py --shot 02 --ffmpeg PATH_TO_FFMPEG` encodes and checks Shot 02. The active extended export server is on port 4180. A new server defaults to port 4179 unless `OPENING_EXPORT_PORT` is set.

## Shot 03 handoff

The user explicitly marked Shot 02 passed and requested Shot 03. The [Shot 03 package](exports/shot-03/README.md) contains a six-second 720p blockout, the approved film-style image, a clear English document-layout reference, the short Chinese prompt and the bracketed English narration/SRT. The camera approaches the apprenticeship record, keeping Nate's and Elias's name fields and their shared seal visible. No father likeness, hands or page-turning performance is introduced.

Export with `?export=03&t=14`, then encode with `encode-shot.py --shot 03 --ffmpeg PATH_TO_FFMPEG`. The active handoff preview is `http://127.0.0.1:4180/exports/shot-03/`. Select 16:9 landscape and 720p in the generation interface itself; a portrait document reference must not determine the output aspect ratio.

### Shot 03 tabletop revision - 2026-11-19

The user accepted the revised wooden desk and requested Shot 04. Use the local-rendered result directly for Shot 03; model generation is optional. The writing desk uses bundled CC0 Poly Haven Wood Table 001 color, OpenGL normal and calibrated roughness maps. This material is confined to the study tabletop. The composition, camera and paper typography retain their established settings.

## Shot 04 handoff

[Shot 04](exports/shot-04/README.md) isolates the father's letter as an eight-second 720p shot. The letter's English fountain-pen text names Mist Harbor and the missing sailors, addresses Nate and carries Elias Ward's signature. The camera approaches the letter slowly, keeping the salutation and signature in frame. The handoff includes a concise Chinese prompt, an unchanged accepted Shot 03 continuity frame, a controlled letter reference and bracketed English narration/SRT. Export with `?export=04&t=20`, then encode with `encode-shot.py --shot 04 --ffmpeg PATH_TO_FFMPEG`.

## Shots 04 and 05 local delivery

The user explicitly requests local rendering for both shots, refining the lamp and small props before exporting. No video-model generation, new prompts or ZIP packages are needed. Provide separate direct video links. Historical generation reference files remain archival.

Both shots share smooth enamel and turned brass lamp geometry, a shouldered glass inkwell, dip pen, irregular stamped wax seal, glazed magnifier and layered leather notebook in `study-props.js`. Shot 05 adds the bound journal's spine, paper edges and ribbon. The closed notebook has been moved clear of the sketch title and tower. Both exports are 8 seconds, 1280 x 720, 16:9, 30 fps and silent. [Shot 04](exports/shot-04/) shows the letter; [Shot 05](exports/shot-05/) shows the bell tower sketch. The revised outputs await the user's visual review.

## Shot 07 handoff

The user has requested Shot 07 after receiving Shot 06's motion prompt. [Shot 07](exports/shot-07/README.md) shows Nate beside a train window as the city passes away and reveals the coast. It uses a seven-second, 720p reference video, the unchanged approved film-style image, the original character portrait and a concise Chinese prompt. No narration or sound is required. Individual files are supplied directly.

The train scene now preserves the hat and upper body, keeps the seat behind Nate and separates fast nearby poles, receding city buildings and slow distant coastline. The portrait remains a blocking/identity placeholder. Export with `?export=07&t=44`, then `encode-shot.py --shot 07 --ffmpeg PATH_TO_FFMPEG`. Shot 06 remains at planning/prompt stage; advancing to 07 does not assert that a finished 06 exists.

## Shot 08 handoff

The user now requests [Shot 08](exports/shot-08/README.md): an eight-second approach to the outer reef. The small boat with Nate is foreground, the quarantine station sits on the near reef, and the mainland harbor and pointed bell tower remain beyond open water. The boat advances and bobs gently; a cropped upper-body portrait blocks the seated passenger. The shot ends afloat, preserving the later shadow encounter and docking beats.

The handoff contains the silent 720p blockout, unchanged style and identity images, concise Chinese prompt and separate bracketed English narration TXT/SRT. Export with `?export=08&t=51`, then `encode-shot.py --shot 08 --ffmpeg PATH_TO_FFMPEG`. This is reference preparation for model refinement; no generated finished Shot 08 is recorded.

## Shot 09 handoff

[Shot 09](exports/shot-09/README.md) is the requested nine-second immense fish-shadow encounter. A cropped boat corner at lower right supplies scale while a blurred silhouette travels from right to left below ordinary ripples, followed by its tail and a short return to empty water. Keep eyes, scales, skin, species and supernatural identity unrevealed. There is no narration, audio or clocktower reflection.

The handoff supplies the silent 720p blockout, unchanged approved style image, unchanged clean Shot 08 middle frame for water/boat continuity and a concise Chinese prompt. A hero portrait is unnecessary for the downward view. Export with `?export=09&t=59`, then `encode-shot.py --shot 09 --ffmpeg PATH_TO_FFMPEG`. This is reference preparation; final depth, materials and character viewpoint are specified for model refinement.

## Shot 10 direct export

The user requests direct export of [Shot 10](exports/shot-10/README.md). Retain the local portrait and field-note insert, with a restrained approach and enough headroom for the hat. Deliver an eight-second, silent 720p MP4 and separate bracketed English narration TXT/SRT. No new generation prompt or image-reference handoff is needed. Export with `?export=10&t=68`, then `encode-shot.py --shot 10 --ffmpeg PATH_TO_FFMPEG`.

## Shot 11 handoff

[Shot 11](exports/shot-11/README.md) starts after mooring: Nate heads along the wet pier toward the old quarantine station while the camera advances toward its warm doorway and windows. The boat bobs beside the pier, with mooring lines and the same reef mass as Shot 08. The portrait's movement supplies route and timing; the Chinese prompt requests natural walking toward the building. The exterior ends before the separate Shot 11A home overview.

The ten-second silent 720p reference is supplied with the approved style image, unchanged hero portrait, clean Shot 08 station/boat continuity frame and concise Chinese prompt, as individual files. No narration is required. Exact sign wording remains **Seamen’s Quarantine Station / The Outer Reef** in conventional print; controlled lettering follows model generation. Export with `?export=11&t=76`, then `encode-shot.py --shot 11 --ffmpeg PATH_TO_FFMPEG`.

## Shots 11A-11D direct exports

The user requested individual exports of the existing home overview, Husk introduction, Raven introduction and closed curtained shrines. Each clip is six seconds, 1280 x 720, 16:9, 30 fps and silent. The [four-shot preview](exports/shot-11ABCD/) links the independent MP4 and bracketed English narration files; no ZIP or new generation prompt is needed. All 720 frames across four clips decoded successfully; first/middle/last samples were visually inspected, and all four browser players reached the six-second endpoint without media errors. Existing layer-based artwork and portrait animation are retained.

## Shot 12 closing handoff

[Shot 12](exports/shot-12/README.md) supplies a ten-second, 720p, silent clean reference and a local ending with the exact English film title. Nate stays left of the journal; the desk uses the accepted wood and refined lamp. The camera advances for six seconds and then holds. The ending composite fades the scene at six seconds and introduces conventional Georgia title lettering from 6.35 seconds. The concise Chinese prompt, unchanged numbered references, reusable transparent title and separate bracketed English narration are individual files. Both 300-frame videos passed full decode, sampled-frame review and browser playback to the ten-second endpoint. This does not mark the complete opening or earlier unexported shots as finished.
