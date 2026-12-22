# Artist Country

**What it is for:** Pull a country / region set, 'only French', 'US-only', for geographic theming.

The country or countries the performers of this recording come from (FR for Django Reinhardt, US for Count Basie), so a DJ can build country-themed sets. A collaboration of artists from several countries lists each country once, and a search for one country finds it. The field does not say which artist comes from which country. It is about the performers of this recording: not the composer, not where a release was issued and not where the track was recorded.

## In the tag

<div class="sdts-facts" markdown="1">

- <span>For example</span> <span markdown="span">`FR` · `US` · `SI; HR`</span>
- <span>How many</span> <span markdown="span">one or more values, separated by `; `</span>
- <span>Stored in</span> <span markdown="span">`TXXX:SDTS_ARTIST_COUNTRY`, same `SDTS_` name across ID3 TXXX · Vorbis · MP4</span>

</div>

**Avoid**

- `France` or `French`: use the ISO code `FR`
- `US; US` for two American artists: each country once
- `US; CU; PR` for one New York band with members from three countries: a band has the country it is based in: `US`
- the country where the release was published, or the composer's country: this field is about the performers

<details class="sdts-term" markdown="1">
<summary>Exact rules, for programmers</summary>

- **Field id:** `artist_country`
- **Type:** `enum[] (ISO 3166-1 alpha-2)`
- **Values:** ISO 3166-1 alpha-2 country codes (external standard, not an SDTS vocabulary)
- **Status:** active · Recording character · SDTS-defined

ISO 3166-1 alpha-2 codes in capitals, '; '-separated, each country once, in the order of the artists in TPE1; the first is the lead artist's country. A code, not a name, because a name depends on the language of the reader; an application shows the name. A band counts as one artist: its country is where it was formed or is based, not the passports of its members. A band with no single home gets the country of each of its leaders. For a state that no longer exists, use the present-day country of the place the artist comes from. Unset = unknown; when only some of the artists are known, list the known countries.

</details>

**Related:** [Recording Origin](recording_origin.md)

---
_Generated from [`data/fields.yaml`](https://github.com/rokbjc/SocialDanceTaggingStandard/blob/HEAD/data/fields.yaml) by `scripts/gen_field_docs.py`: do not hand-edit; edit the registry and re-run._
