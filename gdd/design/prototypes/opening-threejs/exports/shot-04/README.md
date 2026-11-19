# Shot 04 - No Word Since

Shot 03, including its revised wood texture, has passed the user's review. Shot 04 shows the father's letter on the same writing desk. The camera moves slowly closer to the letter, retaining the salutation and Elias Ward's signature. The letter explicitly names Mist Harbor and the missing sailors, and retains the instruction to verify the original records.

This is an eight-second local Three.js shot. The user explicitly chose local rendering for Shots 04 and 05, requesting only prop and lamp refinement. No video-model generation is required.

The current revision replaces the faceted cone lamp and cylinders with a smooth green enamel bell shade, turned brass base and stem, shouldered dark glass inkwell, dip pen, irregular stamped wax seal, glazed magnifier and layered leather notebook. Small metal and glass props use a locally generated soft reflection field. The closed notebook is positioned clear of Shot 05's sketch. The accepted wood texture, paper, camera and timing remain the basis of both shots. The previous Shot 04 is preserved in `before-props/`.

## Historical generation references

- Video 1: `shot-04-blockout-720p.mp4` controls layout, camera direction and pace.
- Image 1: `01-shot-03-continuity.png` is the unchanged decoded middle frame of the accepted Shot 03 wood revision. It controls desk material, paper and lamp continuity.
- Image 2: `02-letter-reference.png` is a deterministic English prop-layout reference, with the current letter content and fountain-pen script. Its portrait shape is the paper's shape, not the output aspect ratio.
- Prompt: `shot-04-prompt.txt` is short Chinese. If generating, explicitly select 16:9 landscape and 720p in the model interface.

All items remain still. No page turn, hands, father portrait, ghost or reenactment. The letter establishes his departure; the narration supplies his subsequent absence without establishing his death.

Editorial narration:

> [He went to Mist Harbor to investigate missing sailors.]
>
> [He never returned.]

The supplied SRT includes a brief pause between the two sentences. Narration uses conventional serif typography; only the letter uses fountain-pen script. The MP4 contains clean picture with no subtitles or audio.

## Delivery

Provide individual direct links to the finished local video and optional narration/SRT. Do not create or offer ZIP packages. Historical generation prompts and reference files remain archival; they are not needed for this revision.

Target: 8 seconds, 1280 x 720, 16:9, 30 fps, H.264/yuv420p, no audio stream. Timeline 00:20-00:28; the isolated export excludes the transition into Shot 05 and interface overlays. `metadata.json` and `decode-verification.txt` record encoding and full-frame decode results. First, middle and last samples are provided for composition review.

Verified for the prop revision: all 240 frames decode at the target dimensions, duration and frame rate, with no audio stream. First, middle and final decoded samples were inspected; the salutation, investigation text and signature remain in frame. Browser playback advances normally with no video error. One nonfatal driver precision warning was recorded during initial environment-map preprocessing; it did not prevent rendering, encoding or playback. `preview.jpg` records the revised player. The result is ready for the user's visual review.

To export: start `node export-server.cjs`, open `/?export=04&t=20`, click **Export Shot 04 Frames**, then run `encode-shot.py --shot 04 --ffmpeg PATH_TO_FFMPEG`.
