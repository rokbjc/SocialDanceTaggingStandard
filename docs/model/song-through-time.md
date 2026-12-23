# A song through time

Somebody writes a song. A band records it, others cover it, and years later it comes out again on CD. This page follows a
song through these steps and shows which tags change and which stay the same.

## The song, the recording and the release

| | What it is | What belongs to it |
|---|---|---|
| **Song** | What somebody wrote | [Composer](../standard/fields/id3/tcom.md), [Lyricist](../standard/fields/id3/text.md) |
| **Recording** | One performance of the song | [Artist](../standard/fields/id3/tpe1.md), dance, rhythm, mood, [Relation to Original](../standard/fields/sdts/relation_to_original.md) |
| **Release** | A record, a CD or a stream on which the recording comes out | [Album](../standard/fields/id3/talb.md), [Record Label](../standard/fields/id3/tpub.md), year |

One song can have hundreds of recordings, and one recording can have many releases.

## One song: Stompin' at the Savoy

| When | What happens | Relation to Original | [Original Artist](../standard/fields/id3/tope.md) |
|---|---|---|---|
| **Written** | Edgar Sampson writes it. The composer stays the same on every recording. | | |
| **1934** | Chick Webb's orchestra records it for Columbia. | `original` | empty |
| **January 1936** | Benny Goodman's orchestra records it for Victor and has the bigger hit. | `cover` | Chick Webb |
| **December 1936** | Goodman records it again, now with his quartet. | `cover` | Chick Webb |
| **Later** | Andy Razaf adds lyrics, and singers record it too, among them Ella Fitzgerald with Louis Armstrong. | `cover` | Chick Webb |

- **The hit is not always the original.** Goodman's record is better known, but Webb's came first.
- **Age does not tell.** The records of 1934 and 1936 are both from the swing era. One is the original, the other a cover.
- **The two Goodman records are two recordings.** They share performer, title and year, but it is another band on another
  day.

<small>Sources: [Swing & Beyond](https://swingandbeyond.com/2025/02/16/stomping-at-the-savoy-1934-chick-webb-edgar-sampson-and-benny-goodman-edgar-sampson-1936/) · [Wikipedia](https://en.wikipedia.org/wiki/Stompin%27_at_the_Savoy)</small>

**Not settled:** who wrote it. Sampson stands alone on Webb's record, while Goodman's record also names Goodman and Webb.
The cornetist Rex Stewart said that he took part in writing it.

## Who plays?

| Who plays | Relation to Original | Original Artist |
|---|---|---|
| The first performer on record | `original` | empty |
| The same performer, in a later recording | `re-recording` | empty |
| Somebody else | `cover` | the first performer |
| You do not know | empty | empty |

A cover that imitates the original is still a `cover`. When a band records its own cover again, that is a `cover` too,
because the song is still somebody else's.

If the cover has another title than the song, write the title of the song in
[Original Title](../standard/fields/sdts/original_title.md). If the titles are the same, leave it empty.

## Recorded again, then released again

| When | What happens | Relation to Original | Year | [Original Release Date](../standard/fields/id3/tdor.md) |
|---|---|---|---|---|
| **1941** | Duke Ellington records *Take the "A" Train* for Victor. | `original` | 1941 | 1941 |
| **1952** | He records it again with the singer Betty Roché, for the album *Ellington Uptown*. | `re-recording` | the year of that album | the same year |
| **2004** | The album comes out on CD. | no change | **2004** | no change |

The CD is a new release, not a new recording. The dances, the rhythm and the relation to the original stay as they were.

<small>Sources: Wikipedia, [Take the "A" Train](https://en.wikipedia.org/wiki/Take_the_%22A%22_Train) and [Ellington Uptown](https://en.wikipedia.org/wiki/Ellington_Uptown)</small>

## The same day, played twice

Bands often played a song more than once in the studio. Each time is a **take**. One take came out on the record; another
one sometimes came out many years later, as an *alternate take*. *Shoe Shine Boy* by Jones-Smith, Inc. with Lester Young is
such a case: one take came out in 1936, the other much later on an LP.

Two takes share performer, title and date. What tells them apart is the number on the record:

- The **matrix number** names the side of the record, for example 12345.
- The ending names the **take**: 12345-3 is the third.

Write both in [Matrix and Take](../standard/fields/sdts/matrix_number.md). An alternate take of an original leaves Relation
to Original empty, because it is neither the first record nor a later one. An alternate take of a cover is a `cover`.

<small>Sources: [Jazz Lives](https://jazzlives.wordpress.com/2025/10/22/jones-smith-inc-of-kansas-city-1936/) · Wikipedia, [Matrix number](https://en.wikipedia.org/wiki/Matrix_number)</small>

## What stays and what changes

| Tag | Released again | Another performance |
|---|---|---|
| Composer, Lyricist | stay | stay, unless lyrics are added |
| Relation to Original, Original Artist, Original Title | stay | decide again |
| Matrix and Take | stays | new |
| Original Release Date | stays | new |
| Year, album, label | new | new |
| Dance, rhythm, energy, mood | stay | listen again |
| BPM | check: some transfers run faster or slower | measure again |
