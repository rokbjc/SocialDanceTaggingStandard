<div align="center">

<a href="https://rokbjc.github.io/SocialDanceTaggingStandard/"><img src="docs/images/banner.svg" alt="Which dance is this record for? A record whose ordinary tag says only Jazz, beside the tags that name its dance, rhythmic feel, tempo, genre, mood and energy" width="100%"></a>

**The Social-Dance Tagging Standard (SDTS) writes the answer into the music file.**<br>
For DJs, teachers and dancers, and for the apps they use.

[**Find a dance**](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/dances/) &nbsp;·&nbsp; [**See and hear a rhythm**](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/rhythmic_feel/) &nbsp;·&nbsp; [**Build with it**](#use-it-in-your-app)

[![CI](https://github.com/rokbjc/SocialDanceTaggingStandard/actions/workflows/ci.yml/badge.svg)](https://github.com/rokbjc/SocialDanceTaggingStandard/actions/workflows/ci.yml) [![Docs](https://img.shields.io/badge/docs-read%20online-4051b5)](https://rokbjc.github.io/SocialDanceTaggingStandard/) [![Code: Apache-2.0](https://img.shields.io/badge/code-Apache--2.0-informational)](LICENSE) [![Spec: CC0-1.0](https://img.shields.io/badge/spec-CC0--1.0-informational)](LICENSE-SPEC)

</div>

## Same tempo, different dance

Music can be equally fast and still ask for three different dances. The difference is the **rhythmic feel**: how the music
moves between the beats. Say each line aloud, the tall blocks louder:

[![Three dances at 120 beats per minute. Hustle: boom, boom, boom, boom. Lindy Hop: ding, ding-a, ding, ding-a. Cha-Cha-Cha: long, short, short, long, short, short](docs/images/same-tempo.svg)](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/rhythmic_feel/)

▶️ Hear them: [Straight 4](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/straight-4/) · [Jazz Swing 8ths](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/jazz-swing-8ths/) · [Cha-Cha-Chá](https://rokbjc.github.io/SocialDanceTaggingStandard/model/feels/cha-cha-cha/)

## Three tags find the dance

Nobody has written a dance on this record yet. Its tags say `Big Band`, `Jazz Swing 8ths` and `169` BPM. The rules of the
standard answer:

| | |
|---|---|
| ✅ **Fits** | Lindy Hop, Balboa, East Coast Swing, Solo Jazz, Tap Dance, Fox Trot |
| 🤔 **Listen first** | Laminu, Slow Balboa |
| ❌ **Does not fit** | Tango, Salsa, Viennese Waltz and many more |

An app can do this for a whole library: [selection rules](docs/standard/spec.md#selection-rules).

## What you can look up

No programming needed.

| | |
|---|---|
| 💃 [**Dances**](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/dances/) | From [Lindy Hop](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/lindy-hop/) and [Blues](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/blues/) to [Tango](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/tango-argentino/) and [Salsa](https://rokbjc.github.io/SocialDanceTaggingStandard/model/dances/salsa/): videos, what to listen for, how fast, and how the dance came about |
| 🥁 [**Rhythmic feels**](https://rokbjc.github.io/SocialDanceTaggingStandard/model/vocabulary/rhythmic_feel/) | Patterns that you can see, play and slow down, each with a recording |
| 🏷️ [**Tags**](https://rokbjc.github.io/SocialDanceTaggingStandard/standard/fields/) | Everything you can write about a track, with every allowed value |

## How it works

```mermaid
flowchart LR
    V["🎵 <b>One vocabulary</b><br/>dances, rhythms, moods"] --> F["💾 <b>Tags in your files</b><br/>MP3, M4A, FLAC, Opus, Ogg"]
    F <--> M["🎛️ <b>Your music software</b><br/>MediaMonkey columns"]
    F --> A["🔎 <b>Any app</b><br/>that reads the standard"]
```

The answers stay in the file, so they move with it from one program to another. Where a normal tag exists, such as genre,
mood or BPM, the standard uses it. It adds a tag of its own only where none exists, for example `SDTS_DANCES`.

## Use it in your app

This repository also holds the .NET library. The packages are not on NuGet yet, so reference the project from a clone:

```bash
git clone https://github.com/rokbjc/SocialDanceTaggingStandard.git
dotnet add reference SocialDanceTaggingStandard/dotnet/src/SocialDanceTaggingStandard.Taxonomy
```

```csharp
using SocialDanceTaggingStandard.Taxonomy;
using SocialDanceTaggingStandard.Taxonomy.Selection;

var selector = new SongSelector(SocialDanceVocabulary.LoadDefault());
var song = new SongTags { Genres = ["Big Band"], RhythmicFeel = "Jazz Swing 8ths", Bpm = 169 };

foreach (var dance in selector.Dances)
{
    if (selector.Evaluate(dance, song)?.Group == SelectionGroup.Fits) Console.WriteLine(dance.Canonical);
}
```

- [**.NET library**](dotnet/README.md): the packages, reading and writing files, your own private tags.
- [**Usage scenarios**](docs/standard/usage-scenarios.md): complete examples with code that runs.
- [**The spec**](docs/standard/spec.md): the exact rules, for any language. The [test cases](conformance/README.md) are JSON
  files that every implementation can run.

## Tell us how you tag

> [!NOTE]
> SDTS is an **early draft** (spec `0.3.0-draft`). Tags and values can still change before the first stable release, so this
> is the best time to say what is missing.

Do you DJ or teach? Tell us which tags you use and what you cannot say yet in
[**How do you tag?**](https://github.com/rokbjc/SocialDanceTaggingStandard/discussions/categories/how-do-you-tag). A missing
dance, mood or tag can also go in as an [issue](https://github.com/rokbjc/SocialDanceTaggingStandard/issues/new/choose).

<details>
<summary>What the standard leaves out</summary>

DJ cue points, beat grids and play counts: they belong to the database of a program, not to the file. The caches of audio
analysis stay private to each program.

</details>

## License

- **Specification, values, schemas and test cases** (`docs/`, `data/`, `conformance/`, `schemas/`): public domain under
  [**CC0-1.0**](LICENSE-SPEC).
- **Library code and build tooling** (`dotnet/`, `scripts/`): [**Apache-2.0**](LICENSE).

[`CONTRIBUTING.md`](CONTRIBUTING.md) tells how to propose a change, [`GOVERNANCE.md`](GOVERNANCE.md) how decisions are made.

<a href="https://buymeacoffee.com/rokbjc"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-yellow.png" alt="Buy me a coffee" height="48"></a>
