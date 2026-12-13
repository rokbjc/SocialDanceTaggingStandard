# SocialDanceTaggingStandard — .NET reference implementation

.NET packages (not yet on NuGet; build from source) for the [**Social-Dance Tagging Standard (SDTS)**](https://github.com/rokbjc/SocialDanceTaggingStandard) —
a portable tag standard for social/partner-dance DJ music libraries (swing and blues first, with room for the
wider social-dance world).

Full documentation: **https://rokbjc.github.io/SocialDanceTaggingStandard/**

## Packages

| Package | Role |
|---|---|
| `SocialDanceTaggingStandard` | Format-neutral SDTS model + the `Sync/` 3-way reconcile engine. No taxonomy values, no container deps. |
| `SocialDanceTaggingStandard.Taxonomy` | The normative baseline vocabulary (value sets) + loader + alias/value resolution. Load via `SocialDanceVocabulary.LoadDefault()`. |
| `SocialDanceTaggingStandard.Id3` | ID3v2.4 binding (TagLibSharp): the `SdtsFile` gateway for a whole SDTS record + low-level `ISdtsSource` over `TXXX` + `COMM` frames. |
| `SocialDanceTaggingStandard.Mp4` | MP4 binding (TagLibSharp) for `.m4a`, `.m4b` and `.mp4`: `SdtsFile.OpenMp4`. |
| `SocialDanceTaggingStandard.Vorbis` | Vorbis comment binding (TagLibSharp) for `.opus` and `.ogg`: `SdtsFile.OpenOgg`. |
| `SocialDanceTaggingStandard.MediaMonkey` | MediaMonkey 5 bridge: import / export / 3-way sync vs MediaMonkey's own columns, in MP3, MP4 and Ogg files. |

All target `net8.0`.

## Quick start

```bash
dotnet add package SocialDanceTaggingStandard.Taxonomy
```

```csharp
using SocialDanceTaggingStandard.Taxonomy;

var vocab  = SocialDanceVocabulary.LoadDefault();   // compiled-in baseline vocabulary — no catalog or network
var dances = vocab.Dances("swing");                 // the swing pack's dance dimension
var lindy  = dances.Resolve("#LH");                 // resolve an alias to its canonical term
Console.WriteLine(lindy?.Canonical);                // → "Lindy Hop"
```

The same gateway reads and writes every supported container:

```csharp
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Vorbis;

using SdtsFile mp3  = SdtsFile.OpenId3(new FileInfo("track.mp3"));
using SdtsFile m4a  = SdtsFile.OpenMp4(new FileInfo("track.m4a"));
using SdtsFile opus = SdtsFile.OpenOgg(new FileInfo("track.opus"));
```

`OpenMp4` and `OpenOgg` are C# 14 extension members. In an older language version write
`SdtsFileMp4Extensions.OpenMp4(file)` and `SdtsFileOggExtensions.OpenOgg(file)`.

For tag read/write and sync against real files, see the
[usage scenarios](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/docs/standard/usage-scenarios.md)
and the runnable `dotnet/samples/SocialDanceTaggingStandard.Samples` project.

## License

Dual-licensed: library code is [**Apache-2.0**](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/LICENSE);
the specification, value registry, schemas, and conformance vectors are public domain under
[**CC0-1.0**](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/LICENSE-SPEC).
