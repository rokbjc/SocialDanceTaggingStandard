# Mood

**What it is for:** Steer the room's affect, pull a lift, a cool-down, or a peak by feel, and avoid jarring valence jumps.

The track's emotional feel, placed on the vocabulary's Energy × Valence mood model. Unlike the standalone energy field (raw floor-drive) or theme (listening/event situation), mood is the valence-aware affect descriptor: what the record sounds like emotionally, not just how hard it pushes the room.

## Values

25 values. Select one to read what it means, or open [all of them on one page](../../../model/vocabulary/mood.md).

[Joyful](../../../model/vocabulary/mood.md#joyful "Pure, unfiltered, celebratory happiness that lifts you up without complexity or irony, bright major-key high energy.") · [Playful](../../../model/vocabulary/mood.md#playful "Lighthearted, humorous music with a &#x27;wink&#x27; that makes you smile or laugh, via witty lyrics, performance asides, or surprising musical turns.") · [Hot](../../../model/vocabulary/mood.md#hot "Sexy, high-energy, forward-leaning performance with an erotic charge, full-blooded, brassy, &#x27;I want you&#x27; momentum at medium-to-fast tempo.") · [Confident](../../../model/vocabulary/mood.md#confident "Cool, assured swagger and controlled power that makes you feel unbeatable, strutting tempo, in-the-pocket rhythm, authoritative delivery (Sinatra stepping onstage).") · [Virtuosic](../../../model/vocabulary/mood.md#virtuosic "Technical brilliance on display, speed, harmonic complexity, and athletic musicianship (bebop runs, Art Tatum, Buddy Rich solos) that demands attention rather than serving the dance floor.") · [Wild](../../../model/vocabulary/mood.md#wild "Untamed, raw, chaotic energy where unpredictability is the feature itself, manic, off-the-rails, full of shouts and sudden swells.") · [Intense](../../../model/vocabulary/mood.md#intense "Dramatic, fierce, high-tension music that grabs you by the throat, dark energy that builds and explodes through big dynamic contrasts (minor-key swing, Ellington drama).") · [Driving](../../../model/vocabulary/mood.md#driving "Unstoppable, relentless forward force from a repetitive motor-like rhythm, hypnotic, earthy, in-the-pocket (boogie-woogie ostinato, one-chord Howlin&#x27; Wolf riffs).") · [Warm](../../../model/vocabulary/mood.md#warm "A warm, kind, full-bodied feeling like a hug, bright but unenergetic, often crooner vocals (Nat King Cole, Tony Bennett), suited to intimate and cozy moments.") · [Elegant](../../../model/vocabulary/mood.md#elegant "Graceful, refined, sweet, formal-ballroom-appropriate music, sweet bands and society orchestras for hotel ballrooms and white-tie events; polished and dignified, not hot or wild.") · [Cool](../../../model/vocabulary/mood.md#cool "Restrained, understated, cerebral jazz feeling, the opposite of &#x27;hot&#x27;: intellectual, lyrical, neither happy nor sad (Miles Davis &#x27;Birth of the Cool&#x27;, Lester Young, Chet Baker).") · [Sophisticated](../../../model/vocabulary/mood.md#sophisticated "Harmonically rich, culturally refined, grown-up feeling, Ellington-level composition, Sinatra&#x27;s Capitol period, cabaret elegance for cocktail-hour and black-tie listening.") · [Soulful](../../../model/vocabulary/mood.md#soulful "Gospel/church-influenced emotional expression, melisma, vocal cries, call-and-response, building intensity (Ray Charles, Aretha Franklin, Otis Redding).") · [Groovy](../../../model/vocabulary/mood.md#groovy "A body-rhythm, locked-in &#x27;in the pocket&#x27; feel that immediately makes you sway, the rhythm section is glued together with a strong backbeat.") · [Bluesy](../../../model/vocabulary/mood.md#bluesy "A blues-harmonic, mournful, soulful feeling marked by specific blues markers, blue notes, blues scales, 12-bar feel, microtonal bending (Muddy Waters, BB King).") · [Smooth](../../../model/vocabulary/mood.md#smooth "Elegant, sophisticated, &#x27;cool&#x27; polish, like a midnight cocktail in a jazz club; effortlessly, confidently relaxed beauty.") · [Tender](../../../model/vocabulary/mood.md#tender "Romantic, gentle, loving music that touches the heart, warm, direct, sincere emotion without irony or distance (an honest love song).") · [Dreamy](../../../model/vocabulary/mood.md#dreamy "Floating, starry-eyed music that carries you elsewhere, ambivalent, open &#x27;floating&#x27; harmony evoking moon, stars, and memory; beautiful yet out of reach.") · [Sultry](../../../model/vocabulary/mood.md#sultry "Sensual, smoky, seductive music, darkness that attracts rather than repels, like a dim club of cigarette smoke and whiskey; erotic tension that is dark but not sad.") · [Melancholic](../../../model/vocabulary/mood.md#melancholic "Sad, lonely, nostalgic music, pain expressed through beauty, conveying loss, longing, and isolation; the darkest mood, with unresolved minor-key tension.") · [Haunting](../../../model/vocabulary/mood.md#haunting "Eerie, otherworldly music with lingering, unsettling emotional weight, drones, modal/suspended harmony, reverb and isolation that leave residue after the song ends (Robert Johnson, Skip James).") · [Angry](../../../model/vocabulary/mood.md#angry "Hostile, aggressive, confrontational music, clenched, combative energy aimed outward.") · [Bittersweet](../../../model/vocabulary/mood.md#bittersweet "Happiness and sadness at once, fond but aching, sweet but tinged with loss.") · [Calm](../../../model/vocabulary/mood.md#calm "Peaceful, serene, settled music that puts the room at ease, unhurried and restful.") · [Hopeful](../../../model/vocabulary/mood.md#hopeful "Optimistic, uplifting music that feels like things are looking up, a warm forward lift toward something better.")

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`Joyful` · `Bluesy; Soulful` · `Melancholic` · `Hot; Wild` · `Tender`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TMOO` (ID3 standard frame, canonical home)</span>

</div>

**Avoid**

- `Happy`, not a catalog mood; the nearest is `Joyful`
- `Joyful/Hot`: use `; ` → `Joyful; Hot`
- writing it to `TXXX:MOOD` instead of `TMOO`, that shadows the real standard frame

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `mood`
- **Type:** `enum[]`
- **Values:** SDTS baseline vocabulary -> Moods (canonical names on the Energy x Valence grid)
- **Status:** active · Mood & energy · ID3 standard

Closed enum, multi-value; values joined with '; '. Stored as canonical text; each value carries an Energy axis and a Valence axis, an Energy ordinal 1-10 and a Valence ordinal 1-9 (neutral 5) on the vocabulary's energy×valence mood model (the consumer discretises to a 3×3 / 5×5 grid). Multi-value captures tracks that shift or sit between cells.

</details>

**Related:** [Energy](../sdts/energy.md) · [Valence](../sdts/valence.md) · [Genre](genre.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._
