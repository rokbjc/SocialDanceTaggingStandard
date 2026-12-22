# Vocality

The **vocality** vocabulary: each value's canonical name (what is stored), the aliases that resolve to it, and the axes that make it queryable.

A track stores them in the field [Vocality](../../standard/fields/sdts/vocality.md).

Codes read as `V` (vocal) + an optional **kind** (`X` featured · `S` scat · `W` spoken); `INS` is instrumental. Who sings is the separate dimension [Lead vocal](lead_vocal.md). The combined codes of earlier versions (`VM` male lead, `VXF` featured female, `VSM` scat male) resolve in both dimensions.

| Value | Code | Aliases | Description |
|---|---|---|---|
| <a id="instrumental"></a>**Instrumental** | `INS` | `No Vocal` | No one sings or speaks through the track. |
| <a id="vocal"></a>**Vocal** | `V` | `Male` · `Female` · `Duet` · `Group` · `Vocal Male` · `Vocal Male Lead` · `Vocal Male (lead)` · `Male Vocal` · `Male Lead` · `Vocal M` · `VM` · `Vocal Female` · `Vocal Female Lead` · `Vocal Female (lead)` · `Female Vocal` · `Female Lead` · `Vocal F` · `VF` · `Vocal Duet` · `VD` · `Vocal Group` · `Vocal Ensemble` · `Vocal Ensemble (Male)` · `Vocal Ensemble (Female)` · `Vocal Trio` · `Vocal Trio (Female)` · `Vocal Trio (Male)` · `Vocal Quartet` · `VG` | Sung lyrics carry most of the track; instrumental choruses between the verses do not change that. |
| <a id="feature"></a>**Feature** | `VX` | `Vocal Feature` · `Vocal Male (featured)` · `Vocal Female (featured)` · `Vocal (featured)` · `Vocal Featured` · `Featured Vocal` · `Vocal Cameo` · `VXM` · `VXF` | A mostly instrumental track with one sung part, such as a vocal chorus in a big-band arrangement. |
| <a id="scat"></a>**Scat** | `VS` | `Scat Led` · `Scat Vocal` · `Vocal Scat` · `Vocal Male (featured as Scat)` · `Vocal Female (featured as Scat)` · `VSM` · `VSF` | Vocal, sung mostly in scat syllables instead of lyrics. |
| <a id="spoken"></a>**Spoken** | `VW` | `Spoken Word` · `Talking` · `Vocal Spoken` · `VWM` · `VWF` | Vocal, with the words mostly spoken instead of sung. |

_Generated from [`data/vocabulary/`](https://github.com/rokbjc/SocialDanceTaggingStandard/tree/HEAD/data/vocabulary) by `scripts/gen_vocab_docs.py`: do not hand-edit; edit `data/vocabulary/`, then re-run this._
