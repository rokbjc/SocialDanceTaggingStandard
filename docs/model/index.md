# What the tags say

Every [dance](vocabulary/dances/index.md) and every [rhythmic feel](vocabulary/rhythmic_feel/index.md) has a page that explains it
through its music. This page shows the questions that the standard answers about a track. The **values** come from the [vocabulary](vocabulary/README.md); *how*
they are stored in a file is a separate concern (see [usage scenarios](../standard/usage-scenarios.md)).

## What the tags say about a track

| Group | The question it answers | Why it matters on the floor |
|------|-------------------------|-----------------------------|
| **[Which dance, and when](../standard/fields/README.md#which-dance-and-when)** | Which social dances does this track serve, and for what occasion? | The library is filtered into per-dance pools: "give me Lindy at 180", "a blues set". Genre alone can't answer this. |
| **[Tempo & groove](../standard/fields/README.md#tempo-and-groove)** | How fast, and what feel within that speed? | Two records at the same BPM can be different dances. Feel (swung vs shuffle vs slow-drag) is the lever beyond tempo. |
| **[Mood & energy](../standard/fields/README.md#mood-and-energy)** | What does it feel like, and how hard does it drive the room? | Pacing the night: opener → builder → peak → cool-down, without jarring jumps. |
| **[Sound & ensemble](../standard/fields/README.md#sound-and-ensemble)** | What is the music, and who plays it? | Texture and variety: big-band weight vs a small combo, instrumental vs vocal, avoiding three sax features in a row. |
| **[Recording character](../standard/fields/README.md#recording-character)** | How and when was it captured? | Authenticity vs sound-system impact: a noisy 78 reads vintage but thins out on a big PA. |
| **[Structure & cueing](../standard/fields/README.md#structure-and-cueing)** | What shape is the track, and where should it start and stop? | Tight transitions and routine matching: skip a talky intro, cut a long fade, hit the AABA breaks. |

A seventh group, **[Workflow & trust](../standard/fields/README.md#workflow-and-trust)** (rating, confirmation
gates, schema version), is the curation layer: how a DJ keeps a hand-verified library from being
overwritten by automation.

## Two ideas worth knowing

- **Dance ≠ genre.** *Genre* is what the music **is** (Swing, Chicago Blues); *dance* is what it's **for**
  on the floor. The same Swing record may be Lindy-only or also Balboa depending on tempo and feel, so
  danceability is its own axis.
- **Shorthand resolves to one canonical name.** A DJ may type `LH` or `Lindy`; both resolve to
  **Lindy Hop**. The [vocabulary](vocabulary/README.md) lists every canonical value and its aliases.

## How the layers fit

```mermaid
flowchart LR
    T["Taxonomy<br/>dances, moods, feels<br/>(format-neutral)"] --> B["Binding<br/>ID3v2.4 (MP3), MP4,<br/>Vorbis comments (Opus, Ogg)"]
    B --> F["Tags in your audio files"]
    F <--> S["Sync<br/>MediaMonkey and other tools"]
```

## Where to go next

- **[Vocabulary](vocabulary/README.md)**: every dance with its tempo band, the mood grid, the genres.
- **[Field reference](../standard/fields/README.md)**: one page per field (meaning, values, examples).
- **[Usage scenarios](../standard/usage-scenarios.md)**: for developers, how the tags are stored, synced, and validated.

From the writer to the first record, the covers and the CD, and which tags follow it: [A song through time](song-through-time.md).

The same dance at a social evening and in a contest, with the music of each: [Social dancing and contests](social-and-contests.md).
