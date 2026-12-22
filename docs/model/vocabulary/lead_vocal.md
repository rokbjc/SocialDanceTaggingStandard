# Lead Vocal

The **lead vocal** vocabulary: each value's canonical name (what is stored), the aliases that resolve to it, and the axes that make it queryable.

A track stores them in the field [Lead Vocal](../../standard/fields/sdts/lead_vocal.md).

Split from [Vocality](vocality.md) in spec 0.3.0. A combined value of earlier versions such as `Vocal Male` or `VXF` resolves here to who sings and in Vocality to how much is sung.

| Value | Code | Aliases | Description |
|---|---|---|---|
| <a id="male"></a>**Male** | `M` | `Vocal Male` · `Vocal Male Lead` · `Vocal Male (lead)` · `Vocal Male (featured)` · `Vocal Male (featured as Scat)` · `Male Vocal` · `Male Lead` · `Vocal M` · `VM` · `VXM` · `VSM` · `VWM` | One male singer carries the lead. |
| <a id="female"></a>**Female** | `F` | `Vocal Female` · `Vocal Female Lead` · `Vocal Female (lead)` · `Vocal Female (featured)` · `Vocal Female (featured as Scat)` · `Female Vocal` · `Female Lead` · `Vocal F` · `VF` · `VXF` · `VSF` · `VWF` | One female singer carries the lead. |
| <a id="duet"></a>**Duet** | `D` | `Vocal Duet` · `VD` | Two singers share the lead as equals, in any combination of voices. |
| <a id="group"></a>**Group** | `G` | `Vocal Group` · `Vocal Ensemble` · `Vocal Ensemble (Male)` · `Vocal Ensemble (Female)` · `Vocal Trio` · `Vocal Trio (Female)` · `Vocal Trio (Male)` · `Vocal Quartet` · `VG` | Several singers carry the lead together in harmony or in unison (doo-wop, a harmony trio or quartet, a gospel choir). Backing singers behind one lead do not make a group. |

_Generated from [`data/vocabulary/`](https://github.com/rokbjc/SocialDanceTaggingStandard/tree/HEAD/data/vocabulary) by `scripts/gen_vocab_docs.py`: do not hand-edit; edit `data/vocabulary/`, then re-run this._
