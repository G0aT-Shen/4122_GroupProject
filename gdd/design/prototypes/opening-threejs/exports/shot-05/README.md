# Shot 05 - A Page to Follow

An eight-second local Three.js shot of the father's journal, showing the chapel and north bell tower. The slow oblique approach preserves the tower's pointed roof, clock, chapel and English annotation. The book stays still; no hands or page turn appear. The father's appearance remains limited to documents.

Shot 05 shares the accepted wooden desk and the refined props from Shot 04: green enamel reading lamp, turned brass parts, glass inkwell, stamped wax seal, glazed magnifier and layered leather notebook. The journal has a rounded cover, spine, page edges and ribbon. The closed notebook has been moved clear of the sketch's title and tower. No video-model generation is required.

Editorial narration: **[The last page of his journal shows the harbor’s bell tower.]** The SRT suggests 0.7-7.35 seconds. Narration uses conventional serif lettering; only paper entries and annotations use fountain-pen script. The clean MP4 has no subtitles or audio.

Target: 8 seconds, 1280 x 720, 16:9, 30 fps, H.264/yuv420p, zero audio streams. Timeline 00:28-00:36, isolated from the transition into Shot 06. The current encode and full decode are recorded in `metadata.json` and `decode-verification.txt`; first, middle and last frames are supplied for visual review.

Verified: all 240 frames decode, and browser playback advances at the expected dimensions and duration with no video error or browser warning/error. The decoded first, middle and final frames were inspected: the sketch title, entire bell tower and its annotation remain clear of the notebook. Some lower-page marginal notes leave the frame during the approach; the tower remains the focus. `preview.jpg` records the player. Final aesthetic acceptance remains with the user.

Deliver individual video and optional SRT links. No ZIP packages or generation prompts are needed. To export again: start `node export-server.cjs`, open `/?export=05&t=28`, click **Export Shot 05 Frames**, then run `encode-shot.py --shot 05 --ffmpeg PATH_TO_FFMPEG`.
