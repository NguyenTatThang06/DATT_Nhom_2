# Farm Morning — Minigame 6

Original demo composition and procedural synthesis created for DATT_Nhom_2, 2026-11-14.
No downloaded recordings, external samples, existing songs or Genshin OST were used.
The editable composition and synthesis source is `Minigame6RhythmSetup.cs`.
These generated assets may be used, modified and redistributed with this project; no third-party sample attribution is required.

- Tempo: 100 BPM; 4/4; four two-bar phrases; 32 beats = 19.2 seconds of backing.
- Harmony: C | C; Am | Am; Fmaj7 | Fmaj7; G | C.
- Backing: low-register strummed chords, alternating root/fifth bass, soft kick, wooden percussion and shaker.
- Performance: IDs 0–5 map to C4/D4/E4/G4/A4/B4. Only the player's input triggers these six melody clips.
- Count-in: four wood hits, 2.4 seconds. Each attempt gets its own scheduled count-in.
- PCM WAV, mono, 44.1 kHz, 16-bit. Every backing is exactly 211680 samples (4.8 seconds).
- Samples use short attack/release envelopes; the generator rejects clipping.
- Import: PCM, Decompress On Load, Preload Audio Data, no background loading or streaming.

`startBeat` identifies the phrase's position in the full composition (0, 8, 16, 24).
Each backing starts at local sample zero; `beatOffset` is relative to that phrase.
Do not trim leading silence, add MP3 encoder delay or change BPM without regenerating/re-authoring matching audio and charts.

Regenerate through **Tools → Minigame 6 → Generate original demo and configure scene**.
This intentionally resets the demo asset and the Minigame 6 scene's available-sheet list; do not run it over custom chart edits without reviewing them first.
