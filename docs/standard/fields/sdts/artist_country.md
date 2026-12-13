# Artist Country &nbsp;·&nbsp; `artist_country`

> Pull a country / region set — 'only French', 'US-only' — for geographic theming.

[← Field catalog](../README.md) · [Spec](../../spec.md) · [Registry](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) · [Interop](../../../sync/tool-comparison.md)

| | |
|---|---|
| **Type** | `enum[] (ISO 3166-1 alpha-2)` · multi · delimiter `;` |
| **Values** | ISO 3166-1 alpha-2 country codes (external standard, not an SDTS vocabulary) |
| **Tag** | `TXXX:SDTS_ARTIST_COUNTRY` — same `SDTS_` name across ID3 TXXX · Vorbis · MP4 |
| **Status** | active · Recording character · SDTS-defined |

The country or countries the performers of this recording come from (FR for Django Reinhardt, US for Count Basie), so a DJ can build country-themed sets. A collaboration of artists from several countries lists each country once, and a search for one country finds it. The field does not say which artist comes from which country. It is about the performers of this recording: not the composer, not where a release was issued and not where the track was recorded.

**Values.** ISO 3166-1 alpha-2 codes in capitals, '; '-separated, each country once, in the order of the artists in TPE1; the first is the lead artist's country. A code, not a name, because a name depends on the language of the reader; an application shows the name. A band counts as one artist: its country is where it was formed or is based, not the passports of its members. A band with no single home gets the country of each of its leaders. For a state that no longer exists, use the present-day country of the place the artist comes from. Unset = unknown; when only some of the artists are known, list the known countries.

**Examples.** ✓ `FR` · `US` · `SI; HR`

**Avoid.**
- `France` or `French` — use the ISO code `FR`
- `US; US` for two American artists — each country once
- `US; CU; PR` for one New York band with members from three countries — a band has the country it is based in: `US`
- the country where the release was published, or the composer's country — this field is about the performers

**Related.** [Recording Origin](recording_origin.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py` — do not hand-edit; edit the registry and re-run._
