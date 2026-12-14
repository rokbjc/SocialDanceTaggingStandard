# Interop check

The release check of requirement STD-N-02: other tools read a file that SDTS wrote, and frames SDTS does not own stay
unchanged. Repeat it before a release that changes how a container is written.

## Last run: 2026-12-13

Files: generated tones in `.mp3`, `.m4a`, `.opus`, `.ogg` and `.flac`. Tools: mutagen 1.47.0 (the tag library of
MusicBrainz Picard, Quod Libet and beets) and FFmpeg 8.0.1.

| Step | Result in all five formats |
|---|---|
| mutagen writes a foreign field and lyrics (in `.mp3` also `PRIV`), and a cover in `.mp3`, `.m4a` and `.flac` | |
| SDTS writes title, artists, composer, label, credits, genre, mood, tempo, rating, languages, dances, countries and energy | |
| mutagen reads the file | every value is in its standard frame or `SDTS_*` field; foreign fields, lyrics and covers are unchanged |
| FFmpeg decodes the audio before and after | the same checksum |
| mutagen changes the title and saves; SDTS reads the file | the new title; every other value is unchanged |

Differences in display, not in the stored data:

- FFmpeg shows only the first of several artists or genres of an `.mp3` file.
- A tool without support for several values shows `A; B` in `.m4a`, because MP4 holds one joined value.

MediaMonkey 2024 changes some fields when it saves a file; the rules **MP4 atoms**, **Vorbis comments** and **Credits**
in the [spec](../standard/spec.md#conformance) describe each case. MediaMonkey was not part of this run.
