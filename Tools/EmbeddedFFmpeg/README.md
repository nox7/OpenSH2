# Embedded Bink playback (Windows x64)

This is the default UI playback backend. It reads the Firefly logo, intro, menu
background and curtain Bink files through FFmpeg libraries inside the Unity
process.

## Licensing

- FFmpeg version: `n8.1.4-18-g22b33bc196-20261211`.
- FFmpeg source: <https://github.com/FFmpeg/FFmpeg/tree/22b33bc196> (unmodified).
- Build provider and recipes: <https://github.com/FFmpeg-Builds/FFmpeg-Builds>.
- Pinned build: <https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/tag/autobuild-2026-12-11-12-45>.
- Archive: `ffmpeg-n8.1.4-18-g22b33bc196-win64-lgpl-shared-8.1.zip`.
- SHA-256: `b1f3e1db6c559c6af2848ff727dbb719cf0a5b91a8b0c62e307ddf89851ef7c5`.
- This particular build uses **LGPL v3** (`--enable-version3`, without
  `--enable-gpl`); it is dynamically linked. Setup copies its license beside the
  runtime DLLs. Only dynamically linked runtime libraries are needed by the game.

The generated third-party binaries are not committed.
