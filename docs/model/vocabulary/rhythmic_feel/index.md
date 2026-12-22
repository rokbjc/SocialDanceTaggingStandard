# Rhythmic Feel

The **rhythmic feel** vocabulary: each value's canonical name (what is stored), the aliases that resolve to it, and the axes that make it queryable.

A track stores them in the field [Rhythmic Feel](../../../standard/fields/sdts/rhythmic_feel.md).

Axes, **pulse** ([2](#ax-pulse-2), [3](#ax-pulse-3), [4](#ax-pulse-4), [mixed](#ax-pulse-mixed)); **subdivision** ([straight](#ax-subdivision-straight), [triplet](#ax-subdivision-triplet), [bass-feel](#ax-subdivision-bass-feel), [mixed](#ax-subdivision-mixed)); **accent** ([on-beat](#ax-accent-on-beat), [off-beat](#ax-accent-off-beat), [backbeat](#ax-accent-backbeat), [clave](#ax-accent-clave), [none](#ax-accent-none)); **cluster** (swing, bass-line, shuffle, compound-triplet, straight, waltz, latin, brazilian, march, tango).

Grouped by **dance scene**, each feel appears under the scene(s) whose dances use it, anchor feels first; importance is scene-relative, so there is no global tier.

## Swing

<a id="feel-backbeat"></a>

<a id="backbeat"></a>

### 🥁 Backbeat `BKB`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [backbeat](#ax-accent-backbeat)

Straight 8ths over 4 beats with the snare accenting beats 2 and 4 while the kick plays 1 and 3, the signature rock & roll, R&B and soul feel.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Shuffle** | it is straight (not triplet) and defined by its 2-and-4 snare accent rather than an internal subdivision. |

🔊 [Hear and see Backbeat](../../feels/backbeat.md)

<sub>Aliases: 2-and-4 · Snare Backbeat</sub>

<a id="feel-boogie-shuffle"></a>

<a id="boogie-shuffle"></a>

### 🎹 Boogie Shuffle `BGE`

pulse: [4](#ax-pulse-4) · subdiv: [mixed](#ax-subdivision-mixed) · accent: [on-beat](#ax-accent-on-beat)

The piano left hand (or bass) drives eight notes per bar ('8 to the bar') as a rolling motor, the signature of boogie-woogie; the notes are usually swung, sometimes nearly even.

**Distinguishing trait:** the rolling low line carries the feel rather than the drums of Shuffle, and it has eight notes per bar rather than the four of Walking 4.

🔊 [Hear and see Boogie Shuffle](../../feels/boogie-shuffle.md)

<sub>Aliases: Boogie · Boogie 8-to-bar · 8-to-the-bar · 8 to the Bar · Boogie Slow · Rockabilly Piano</sub>

<a id="feel-jazz-swing-8ths"></a>

<a id="jazz-swing-8ths"></a>

### 🎷 Jazz Swing 8ths `SW8`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [off-beat](#ax-accent-off-beat)

The 8th notes are swung in a triplet feel (first 8th ~2/3, second ~1/3 of a triplet), giving a light bouncing pulse over 4 beats per bar; it is the foundational feel of the swing era.

**Distinguishing trait:** lighter and less accented than Shuffle (jazz context vs. blues), and unlike Straight 4 the 8ths are uneven.

🔊 [Hear and see Jazz Swing 8ths](../../feels/jazz-swing-8ths.md)

<sub>Aliases: Swing 8ths · Swing · Jazz Swing · Swung 8ths · Swinging</sub>

<a id="feel-jump-shuffle"></a>

<a id="jump-shuffle"></a>

### ⚡ Jump Shuffle `JMP`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

An uptempo, driving shuffle with punchy horn riffs and a backbeat that is light in early jump blues (Louis Jordan) and hard in early R&B (Wynonie Harris, Big Joe Turner).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **plain Shuffle** | it is the faster, horn-driven variant |
| **Boogie Shuffle** | it rides a walking bass and horn hooks rather than a boogie-woogie bass pattern. |

🔊 [Hear and see Jump Shuffle](../../feels/jump-shuffle.md)

<sub>Aliases: Jump-Blues Shuffle</sub>

<a id="feel-two-beat"></a>

<a id="two-beat"></a>

### ✂️ Two-Beat `2BT`

pulse: [2](#ax-pulse-2) · subdiv: [bass-feel](#ax-subdivision-bass-feel) · accent: [on-beat](#ax-accent-on-beat)

A pre-swing 'oom-pah' feel that stresses beats 1 and 3 in 4/4, with the bass on the roots and banjo/guitar on the afterbeats, characteristic of Dixieland, ragtime and New Orleans hot jazz.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Jazz Swing 8ths** | it is bouncier, more duple and less legato (1927 Armstrong Hot Five vs 1937 Goodman big band). |

🔊 [Hear and see Two-Beat](../../feels/two-beat.md)

<sub>Aliases: Two Beat · 2-Beat · 2 Beat · Cut Time · Cut-Time · Alla Breve · Early Swing · Ragtime Two-Beat · Ragtime syncopation</sub>

<a id="feel-walking-4"></a>

<a id="walking-4"></a>

### 🚶 Walking 4 `WLK`

pulse: [4](#ax-pulse-4) · subdiv: [bass-feel](#ax-subdivision-bass-feel) · accent: [on-beat](#ax-accent-on-beat)

A 4-beat bass feel where the bass line plays a melodic note on every beat (four quarter notes per bar), often with chromatic walk-ups, rather than skipping beats.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Two-Beat** | the bass walks all four beats instead of hitting only 1 and 3; it is orthogonal to swing subdivision and usually layered with Jazz Swing 8ths. |

🔊 [Hear and see Walking 4](../../feels/walking-4.md)

<sub>Aliases: Walking · Walking Bass · Four-on-the-floor (jazz)</sub>

<a id="feel-manouche-swing"></a>

<a id="manouche-swing"></a>

### 🎸 Manouche Swing `MAN`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

The gypsy-jazz 'la pompe' rhythm-guitar technique: two or more rhythm guitars strum all four beats with an alternating down-up chop and more weight on 2 and 4, to create nonstop drive without drums.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Jazz Swing 8ths** | it is a specific rhythm-guitar technique (rather than the melodic swing of soloists) and carries a subtle swing bias absent from a perfectly even Straight 4. |

🔊 [Hear and see Manouche Swing](../../feels/manouche-swing.md)

<sub>Aliases: La Pompe · Pompé · Gypsy Swing · Django Swing</sub>

<a id="feel-rockabilly"></a>

<a id="rockabilly"></a>

### 🕺 Rockabilly `RKB`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

A triplet-leaning shuffle with a slapping upright bass and a driving backbeat, the 1950s country-meets-rock-and-roll feel of early Sun Records (Carl Perkins, early Elvis).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Backbeat** | it carries a shuffle bias and a slap-bass attack rather than straight 8ths |
| **Boogie Shuffle** | it is guitar-and-slap-bass rather than boogie-piano driven. |

🔊 [Hear and see Rockabilly](../../feels/rockabilly.md)

<a id="feel-straight-4"></a>

<a id="straight-4"></a>

### ⬛ Straight 4 `STG`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

Even, non-swung 8th notes over a 4-beat pulse, with no triplet feel, usually with the bass drum on every beat; typical of disco and electronic music.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Jazz Swing 8ths** | the 8ths are all equal length (a metronomic 'da-da-da-da' rather than the swung 'ne-ke-den'). |

🔊 [Hear and see Straight 4](../../feels/straight-4.md)

<sub>Aliases: Straight 4/4 · Four-on-the-floor · Electronic 4-on-the-floor</sub>

<a id="feel-stride"></a>

<a id="stride"></a>

### 👣 Stride `STR`

pulse: [4](#ax-pulse-4) · subdiv: [bass-feel](#ax-subdivision-bass-feel) · accent: [on-beat](#ax-accent-on-beat)

A solo-piano left-hand feel that alternates a low bass note on beats 1 and 3 with a mid-range chord on beats 2 and 4 ('oom-pah-oom-pah'), rooted in the Harlem stride tradition.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Walking 4** | the left hand alternates bass and chord rather than walking a bass note on every beat. |

🔊 [Hear and see Stride](../../feels/stride.md)

<sub>Aliases: Stride Piano</sub>

<a id="feel-bebop"></a>

<a id="bebop"></a>

### 💫 Bebop `BOP`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [off-beat](#ax-accent-off-beat)

A fast swung-triplet feel with off-beat accents and a light ride-cymbal pulse, the agile small-group jazz feel of 1940s bebop (Charlie Parker, Dizzy Gillespie).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Jazz Swing 8ths** | it runs faster and more virtuosic with sharper off-beat phrasing |
| **Hard Bop Swing** | it is lighter and less blues/gospel-inflected. |

🔊 [Hear and see Bebop](../../feels/bebop.md)

<sub>Aliases: Be-Bop</sub>

<a id="feel-hard-bop"></a>

<a id="hard-bop-swing"></a>

### 🔥 Hard Bop Swing `HBP`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [off-beat](#ax-accent-off-beat)

A swung-triplet feel with off-beat accents carrying a heavier blues-and-gospel groove, the soulful 1950s-60s development of bebop (Art Blakey, Horace Silver).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Bebop** | it is more grounded with a stronger blues/gospel pocket rather than fast, light bebop phrasing. |

🔊 [Hear and see Hard Bop Swing](../../feels/hard-bop-swing.md)

<sub>Aliases: Hard Bop</sub>

## Blues

<a id="feel-blues-shuffle"></a>

<a id="blues-shuffle"></a>

### 💙 Blues Shuffle `BLS`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

The unmarked mid-tempo triplet shuffle with a backbeat that underpins most twelve-bar blues, the default blues-dance shuffle feel.

**Distinguishing trait:** vs the parent Shuffle it is explicitly blues-scoped rather than the jump/Chicago archetype, and vs the regional variants (Chicago, Delta, Piedmont, NOLA, Swamp) it carries no specific scene, so use it when no regional flavor is identified.

🔊 [Hear and see Blues Shuffle](../../feels/blues-shuffle.md)

<a id="feel-chicago-shuffle"></a>

<a id="chicago-shuffle"></a>

### 🏙️ Chicago Shuffle `CHI`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

A medium-tempo electric-blues shuffle with triplet 8ths and a hard backbeat, the band-tight ensemble groove of post-war Chicago blues (Muddy Waters, Little Walter).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **generic Shuffle** | it is the amplified, full-band Chicago variant |
| **Jump Shuffle** | it sits slower and is guitar/harmonica-led rather than horn-driven. |

🔊 [Hear and see Chicago Shuffle](../../feels/chicago-shuffle.md)

<a id="feel-compound-triplet"></a>

<a id="compound-triplet"></a>

### 🌀 Compound Triplet `C12`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [on-beat](#ax-accent-on-beat)

A slow rolling 12/8 feel where each of the 4 felt beats divides into three even 8ths, giving a long, swaying, smooth character (slow blues ballads, doo-wop, gospel).

**Distinguishing trait:** smooth and rolling rather than Shuffle's hard bounce, because all three notes of each beat are played; the snare may still mark 2 and 4.

🔊 [Hear and see Compound Triplet](../../feels/compound-triplet.md)

<sub>Aliases: 12/8 · Slow 12/8 · Rolling Triplet · 12-8 · 12-8 Feel</sub>

<a id="feel-slow-drag"></a>

<a id="slow-drag"></a>

### 🐌 Slow Drag `SDR`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

A very slow triplet/shuffle feel (roughly 40-75 BPM) with soft, held-back accents, the signature blues-dance feel for intimate slow socials.

**Distinguishing trait:** shares Shuffle's triplet subdivision but is set apart primarily by its much slower tempo and gentler, non-bouncy intensity.

🔊 [Hear and see Slow Drag](../../feels/slow-drag.md)

<sub>Aliases: Slow Blues Shuffle · Slow Blues</sub>

<a id="feel-soul-shuffle"></a>

<a id="soul-shuffle"></a>

### 💜 Soul Shuffle `SOU`

pulse: [4](#ax-pulse-4) · subdiv: [mixed](#ax-subdivision-mixed) · accent: [backbeat](#ax-accent-backbeat)

A shuffle with a mixed straight/triplet feel and a firm backbeat, blending a soul/R&B horn-and-organ sensibility into the groove (1960s-70s soul).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Blues Shuffle** | it carries a smoother soul phrasing and its subdivision is mixed rather than strictly triplet |
| **R** | &B Shuffle it leans warmer and more polished. |

🔊 [Hear and see Soul Shuffle](../../feels/soul-shuffle.md)

- **Jazz Swing 8ths** `SW8`, also danced here; see [Swing](#feel-jazz-swing-8ths).

<a id="feel-nola-shuffle"></a>

<a id="nola-shuffle"></a>

### ⚜️ NOLA Shuffle `NLA`

pulse: [4](#ax-pulse-4) · subdiv: [mixed](#ax-subdivision-mixed) · accent: [backbeat](#ax-accent-backbeat)

A New Orleans shuffle with a backbeat and 8ths between straight and triplet, carrying a loose, syncopated street-parade lilt rooted in the city's piano-and-drums tradition (Professor Longhair, Fats Domino).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Chicago Shuffle** | it swings looser and more rolling |
| **Second Line** | it is a band shuffle rather than the brass-band parade beat. |

🔊 [Hear and see NOLA Shuffle](../../feels/nola-shuffle.md)

<sub>Aliases: New Orleans Shuffle</sub>

<a id="feel-rb-shuffle"></a>

<a id="r-b-shuffle"></a>

### 🎙️ R&B Shuffle `RNB`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

A triplet shuffle with a strong backbeat in the classic rhythm-and-blues mold, vocal-forward with horns and a danceable mid-tempo bounce.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Jump Shuffle** | it is slower and less frantic |
| **Soul Shuffle** | it stays strictly triplet rather than mixed. |

🔊 [Hear and see R&B Shuffle](../../feels/r-b-shuffle.md)

<sub>Aliases: Rhythm & Blues Shuffle</sub>

<a id="feel-retro-soul-shuffle"></a>

<a id="retro-soul-shuffle"></a>

### 📻 Retro Soul Shuffle `RSO`

pulse: [4](#ax-pulse-4) · subdiv: [mixed](#ax-subdivision-mixed) · accent: [backbeat](#ax-accent-backbeat)

A modern revival of the soul shuffle with a mixed straight/triplet feel and backbeat, recorded to evoke vintage 1960s soul (Daptone-style retro-soul, Sharon Jones, Amy Winehouse).

**Distinguishing trait:** musically near-identical to Soul Shuffle but flagged as a contemporary throwback recording rather than a period-original.

🔊 [Hear and see Retro Soul Shuffle](../../feels/retro-soul-shuffle.md)

<a id="feel-delta-shuffle"></a>

<a id="delta-shuffle"></a>

### 🛶 Delta Shuffle `DLT`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [on-beat](#ax-accent-on-beat)

A triplet shuffle in the Mississippi Delta acoustic-blues tradition, raw and often loosely metered around a droning slide or fingerpicked guitar (Son House, Robert Johnson lineage).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Piedmont Shuffle** | it is darker and heavier, with one droning bass note instead of an alternating bass, and rougher than the band-tight Chicago Shuffle. |

🔊 [Hear and see Delta Shuffle](../../feels/delta-shuffle.md)

<a id="feel-nola-rhumba"></a>

<a id="nola-rhumba"></a>

### 🥥 NOLA Rhumba `NRH`

pulse: [4](#ax-pulse-4) · subdiv: [mixed](#ax-subdivision-mixed) · accent: [clave](#ax-accent-clave)

A New Orleans groove with a mixed feel built over a clave/habanera-derived accent, the 'rhumba-boogie' that grafts a Latin tinge onto a rolling NO beat (Professor Longhair).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Latin Clave** | it is a New Orleans piano-blues feel using the clave as a flavor rather than a true Afro-Cuban band pattern |
| **NOLA Shuffle** | it rides a Latin accent instead of a straight shuffle. |

🔊 [Hear and see NOLA Rhumba](../../feels/nola-rhumba.md)

<sub>Aliases: Rhumba Boogie · New Orleans Rhumba</sub>

<a id="feel-piedmont-shuffle"></a>

<a id="piedmont-shuffle"></a>

### 🏔️ Piedmont Shuffle `PMT`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [on-beat](#ax-accent-on-beat)

A triplet shuffle tied to the East Coast Piedmont blues tradition, built around fingerpicked acoustic guitar with an alternating-bass ragtime lilt (Blind Boy Fuller, Rev. Gary Davis).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Delta Shuffle** | it is brighter and more syncopated with a ragtime bounce rather than a heavy, dragging groove. |

🔊 [Hear and see Piedmont Shuffle](../../feels/piedmont-shuffle.md)

<a id="feel-rock-shuffle"></a>

<a id="rock-shuffle"></a>

### 🤘 Rock Shuffle `RCK`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

An uptempo triplet shuffle with a heavy backbeat driven by electric guitar and a rock band, the blues-rock shuffle of acts like ZZ Top and Stevie Ray Vaughan.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Blues Shuffle** | it is harder and more amplified with a rock attack |
| **Jump Shuffle** | it is guitar-driven rather than horn-driven. |

🔊 [Hear and see Rock Shuffle](../../feels/rock-shuffle.md)

<a id="feel-swamp-shuffle"></a>

<a id="swamp-shuffle"></a>

### 🐊 Swamp Shuffle `SWP`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

A slow, greasy triplet shuffle with a backbeat from the Louisiana swamp-blues tradition, sparse and laid-back with a heavy lazy pocket (Slim Harpo, Lightnin' Slim).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Blues Shuffle** | it sits slower and dirtier with a dragging swamp feel |
| **NOLA Shuffle** | it is rural and minimal rather than parade-influenced. |

🔊 [Hear and see Swamp Shuffle](../../feels/swamp-shuffle.md)

## Tango (Argentine)

<a id="feel-habanera"></a>

<a id="habanera"></a>

### 🌹 Habanera `HAB`

pulse: [2](#ax-pulse-2) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A 19th-century Cuban bass figure (dotted-8th + 16th + 8th + 8th) repeating in a 2-beat frame, the 'Spanish tinge' that fed early New Orleans jazz, blues and Argentine tango.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Latin Clave** | it is a per-bar bass pattern rather than clave's 5-note cross-bar accent pattern. |

🔊 [Hear and see Habanera](../../feels/habanera.md)

<sub>Aliases: Tango Habanera</sub>

<a id="feel-milonga-traspie"></a>

<a id="milonga-con-traspie"></a>

### 🪗 Milonga con Traspié `MTR`

pulse: [2](#ax-pulse-2) · subdiv: [straight](#ax-subdivision-straight) · accent: [off-beat](#ax-accent-off-beat)

The playful milonga whose dancers add traspié (contratiempo double-steps) over the habanera frame.

**Distinguishing trait:** it shares its bass figure with Habanera; use it for a track whose breaks and off-beats invite the double steps.

🔊 [Hear and see Milonga con Traspié](../../feels/milonga-con-traspie.md)

<sub>Aliases: Traspié · Contratiempo Milonga</sub>

<a id="feel-tango-marcato"></a>

<a id="tango-marcato"></a>

### 🪗 Tango Marcato `TGM`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

The driving 4/4 pulse marking every beat ('marcato in 4') with more weight on 1 and 3, the rhythmic backbone of D'Arienzo-style Golden-Age tango.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Straight 4** | it is bandoneon-led with a heavy, grounded on-beat marking. |

🔊 [Hear and see Tango Marcato](../../feels/tango-marcato.md)

<sub>Aliases: Marcato · Marcato in 4</sub>

<a id="feel-tango-vals"></a>

<a id="tango-vals"></a>

### 🪗 Tango Vals `TVL`

pulse: [3](#ax-pulse-3) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A continuously-flowing 3/4 tango-waltz lilt felt one-per-bar with a strong beat 1, tied to Golden-Age valses.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Waltz** | it is faster and more circular, with one long bass note on beat 1 and light chords on 2 and 3 rather than a square ONE-two-three. |

🔊 [Hear and see Tango Vals](../../feels/tango-vals.md)

<sub>Aliases: Vals Cruzado</sub>

<a id="feel-tango-sincopa"></a>

<a id="tango-sincopa"></a>

### 🪗 Tango Síncopa `TSC`

pulse: [2](#ax-pulse-2) · subdiv: [straight](#ax-subdivision-straight) · accent: [off-beat](#ax-accent-off-beat)

The sharp syncopated tango accent displacing weight onto the off-beat over a 2-felt marcato frame (D'Arienzo, Biagi).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Tango Marcato** | it crisply hits the '1-and' off-beat rather than every even beat. |

🔊 [Hear and see Tango Síncopa](../../feels/tango-sincopa.md)

<sub>Aliases: Síncopa</sub>

- **Waltz** `WLZ`, also danced here; see [Ballroom (International)](#feel-waltz).

## Ballroom (International)

<a id="feel-bolero-rumba"></a>

<a id="bolero-rumba"></a>

### 🕺 Bolero-Rumba `BLR`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [off-beat](#ax-accent-off-beat)

A slow, romantic Cuban 4/4 on a gentle conga pattern with low notes just after beats 3 and 4, the ballad feel the ballroom Rumba is danced to.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Compound Triplet** | its beats divide into two even halves rather than a 12/8 roll |
| **Latin Clave** | it is slow and lyrical. |

🔊 [Hear and see Bolero-Rumba](../../feels/bolero-rumba.md)

<sub>Aliases: Bolero Feel</sub>

<a id="feel-paso-doble-march"></a>

<a id="paso-doble-march"></a>

### 🕺 Paso Doble March `PDM`

pulse: [2](#ax-pulse-2) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A Spanish 2/4 military-march feel (the 'España cañí' cadence) for the ballroom Paso Doble.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Two-Beat** | it carries a flamenco-tinged Spanish march phrasing built around dramatic accents and halts. |

🔊 [Hear and see Paso Doble March](../../feels/paso-doble-march.md)

<a id="feel-viennese-waltz"></a>

<a id="viennese-waltz"></a>

### 💃 Viennese Waltz `VWZ`

pulse: [3](#ax-pulse-3) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A fast rotary 3/4 (~58 mpm) felt one-per-bar, driving continuous natural/reverse turns.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Waltz** | the felt unit is the whole bar, not the individual beat, you swing once per measure, not three times. |

🔊 [Hear and see Viennese Waltz](../../feels/viennese-waltz.md)

<sub>Aliases: Quick Waltz Feel</sub>

<a id="feel-waltz"></a>

<a id="waltz"></a>

### 💃 Waltz `WLZ`

pulse: [3](#ax-pulse-3) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A 3-beats-per-bar pulse ('ONE-two-three') with a strong downbeat, drawn from European ballroom tradition and adopted into jazz from the 1940s onward.

**Distinguishing trait:** its unmistakable triple meter (not 4 or 2 beats) makes it rarely confused with any other feel.

🔊 [Hear and see Waltz](../../feels/waltz.md)

<sub>Aliases: 3/4 · Slow Waltz</sub>

- **Backbeat** `BKB`, also danced here; see [Swing](#feel-backbeat).

- **Cha-Cha-Chá** `CHA`, also danced here; see [Street Latin](#feel-cha-cha-cha).

- **Habanera** `HAB`, also danced here; see [Tango (Argentine)](#feel-habanera).

- **Jazz Swing 8ths** `SW8`, also danced here; see [Swing](#feel-jazz-swing-8ths).

- **Jump Shuffle** `JMP`, also danced here; see [Swing](#feel-jump-shuffle).

- **Latin Clave** `CLV`, also danced here; see [Street Latin](#feel-latin-clave).

- **Samba (Batucada)** `SMB`, also danced here; see [Street Latin](#feel-samba-batucada).

- **Tango Marcato** `TGM`, also danced here; see [Tango (Argentine)](#feel-tango-marcato).

- **Two-Beat** `2BT`, also danced here; see [Swing](#feel-two-beat).

- **Walking 4** `WLK`, also danced here; see [Swing](#feel-walking-4).

<a id="feel-bossa-nova"></a>

<a id="bossa-nova"></a>

### 🏖️ Bossa Nova `BSA`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [clave](#ax-accent-clave)

A Brazilian feel derived from samba crossed with cool jazz: a syncopated guitar chord pattern and a light rim click over a steady, quiet bass.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Latin Clave** | the last stroke of the two-bar pattern comes half a beat later |
| **Straight 4** | it has an identifying bossa guitar comp. |

🔊 [Hear and see Bossa Nova](../../feels/bossa-nova.md)

<sub>Aliases: Bossa · Brazilian</sub>

## Street Latin

<a id="feel-bachata-derecho"></a>

<a id="bachata-derecho"></a>

### 🎸 Bachata (Derecho) `BAC`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A Dominican 4/4 led by the requinto guitar over a steady bongo and güira, with the lowest bongo note and the dancers' tap on beat 4.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Bolero-Rumba** | it is guitar-driven and faster, with an even scrape on every half beat. |

🔊 [Hear and see Bachata (Derecho)](../../feels/bachata-derecho.md)

<sub>Aliases: Bachata Feel</sub>

<a id="feel-cha-cha-cha"></a>

<a id="cha-cha-cha"></a>

### 🕺 Cha-Cha-Chá `CHA`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A square Cuban 4/4 carried by the güiro and a small bell, under the dancers' triple step on 4-and-1.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Latin Clave** | it is squarer and more on-beat, defined by the güiro and the 4-&-1 cha-cha-cha triple rather than the son tumbao. |

🔊 [Hear and see Cha-Cha-Chá](../../feels/cha-cha-cha.md)

<sub>Aliases: Cha Cha Feel</sub>

<a id="feel-kizomba"></a>

<a id="kizomba"></a>

### 🫂 Kizomba `KIZ`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A slow Angolan 4/4 (~80-110 BPM) that grew from semba and zouk, a smooth, grounded pulse emphasising connection over subdivision.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Zouk-Lambada** | it is more grounded with a steady pulse on every beat rather than lambada syncopation. |

🔊 [Hear and see Kizomba](../../feels/kizomba.md)

<sub>Aliases: Kizomba Feel</sub>

<a id="feel-latin-clave"></a>

<a id="latin-clave"></a>

### 🪘 Latin Clave `CLV`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [clave](#ax-accent-clave)

An Afro-Cuban 5-note rhythmic pattern spanning a 2-bar cycle (son/rumba clave) that organizes the whole band, the foundation of son, salsa, mambo and Latin jazz.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Habanera** | it is a two-bar accent pattern rather than a per-bar bass figure, and it is Cuban 4/4 rather than Brazilian (Bossa Nova). |

🔊 [Hear and see Latin Clave](../../feels/latin-clave.md)

<sub>Aliases: Clave · Son Clave · Rumba Clave · Latin · Mambo</sub>

<a id="feel-merengue"></a>

<a id="merengue"></a>

### 🥁 Merengue `MRG`

pulse: [2](#ax-pulse-2) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A fast Dominican 2/4 march built on the tambora drum and güira scrape, an even, driving two-step with a drum roll into the next bar.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Two-Beat** | its tambora/güira instrumentation and clave-free straight march set it apart from the jazz oom-pah. |

🔊 [Hear and see Merengue](../../feels/merengue.md)

<sub>Aliases: Merengue Feel</sub>

<a id="feel-samba-batucada"></a>

<a id="samba-batucada"></a>

### 🥁 Samba (Batucada) `SMB`

pulse: [2](#ax-pulse-2) · subdiv: [straight](#ax-subdivision-straight) · accent: [off-beat](#ax-accent-off-beat)

A Brazilian 2/4 surdo-and-tamborim battery with a strong 'two' and busy 16th-note off-beats, the engine of street and ballroom samba.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Bossa Nova** | it is a full high-energy percussion battery rather than bossa's whispered guitar comp. |

🔊 [Hear and see Samba (Batucada)](../../feels/samba-batucada.md)

<sub>Aliases: Samba Feel · Batucada</sub>

<a id="feel-zouk-lambada"></a>

<a id="zouk-lambada"></a>

### 🕺 Zouk-Lambada `ZLB`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [off-beat](#ax-accent-off-beat)

A Brazilian-zouk 4/4 with a slow, syncopated tum-tchi-tchi spread across the bar for flowing body-wave movement.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Kizomba** | it is lambada-derived with long count-and-a syncopation rather than a grounded steady pulse. |

🔊 [Hear and see Zouk-Lambada](../../feels/zouk-lambada.md)

<sub>Aliases: Brazilian Zouk Feel</sub>

- **Bolero-Rumba** `BLR`, also danced here; see [Ballroom (International)](#feel-bolero-rumba).

- **Habanera** `HAB`, also danced here; see [Tango (Argentine)](#feel-habanera).

## Country

<a id="feel-two-step"></a>

<a id="two-step"></a>

### 🤠 Two-step `2ST`

pulse: [4](#ax-pulse-4) · subdiv: [straight](#ax-subdivision-straight) · accent: [on-beat](#ax-accent-on-beat)

A country/western feel with the bass on beats 1 and 3, guitar or snare on 2 and 4, and straight 8ths, often a light train beat on the snare.

**Distinguishing trait**, musically close to Two-Beat but set apart by its even 8ths and its country instrumentation (fiddle, steel guitar, country vocals)

| vs | how it differs |
|---|---|
| **Western Swing Shuffle** | it does not swing. |

🔊 [Hear and see Two-step](../../feels/two-step.md)

<sub>Aliases: Country Two-Step · Two Step</sub>

- **Waltz** `WLZ`, also danced here; see [Ballroom (International)](#feel-waltz).

<a id="feel-western-swing-shuffle"></a>

<a id="western-swing-shuffle"></a>

### 🐎 Western Swing Shuffle `WSW`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

An uptempo triplet shuffle with a backbeat from the western-swing tradition, swung jazz feel played on fiddle and steel guitar with a country accent (Bob Wills and the Texas Playboys).

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Jump Shuffle** | it carries country/western instrumentation rather than horns |
| **Two-step** | it is a swung shuffle rather than straight 8ths. |

🔊 [Hear and see Western Swing Shuffle](../../feels/western-swing-shuffle.md)

<sub>Aliases: Western Shuffle</sub>

## Cross-genre & listening (no anchoring dance)

No dance in the current packs has one of these feels as its core.

<a id="feel-shuffle"></a>

<a id="shuffle"></a>

### 🔀 Shuffle `SHF`

pulse: [4](#ax-pulse-4) · subdiv: [triplet](#ax-subdivision-triplet) · accent: [backbeat](#ax-accent-backbeat)

Triplet 8ths played long-short with a strong accent on beats 2 and 4, producing a heavy, bouncy, dragging-and-jumping groove that is the backbone of jump and Chicago blues.

**Distinguishing trait:** heavier and more accented than Jazz Swing 8ths, and carried by the drums rather than by the rolling eight-note bass line of Boogie Shuffle.

🔊 [Hear and see Shuffle](../../feels/shuffle.md)

<sub>Aliases: Bouncy Shuffle</sub>

<a id="feel-second-line"></a>

<a id="second-line"></a>

### 🎺 Second Line `2LN`

pulse: [4](#ax-pulse-4) · subdiv: [mixed](#ax-subdivision-mixed) · accent: [backbeat](#ax-accent-backbeat)

The specific New Orleans brass-band parade/procession drum feel: kick on 1 and 3 with a syncopated street-beat snare and dominant bass drum, played by a brass ensemble.

**Distinguishing trait**, 

| vs | how it differs |
|---|---|
| **Two-Beat** | it is the genre-specific NO variant identified by sousaphone/tuba bass, brass-band instrumentation and the syncopated snare. |

🔊 [Hear and see Second Line](../../feels/second-line.md)

<sub>Aliases: NOLA Second Line · Second-Line</sub>

## Axis reference

**Pulse**

- <a id="ax-pulse-2"></a>`2`, Two felt beats per bar, a duple, marching ONE-two pulse (polka, two-beat, habanera).
- <a id="ax-pulse-3"></a>`3`, Three felt beats per bar, the waltz pulse, ONE-two-three.
- <a id="ax-pulse-4"></a>`4`, Four felt beats per bar, the default social-dance pulse, counted in fours.
- <a id="ax-pulse-mixed"></a>`mixed`, The felt pulse shifts or layers across the track, count by the felt beat, not a fixed bar.

**Subdivision**

- <a id="ax-subdivision-straight"></a>`straight`, Each beat divides into even halves, un-swung 8th notes (da-da-da-da).
- <a id="ax-subdivision-triplet"></a>`triplet`, Each beat divides into three, the swung/shuffle lilt where paired 8ths fall long-short.
- <a id="ax-subdivision-bass-feel"></a>`bass-feel`, The motion is carried by a bass line walking or striding on the beats, not by a hi-hat subdivision.
- <a id="ax-subdivision-mixed"></a>`mixed`, A blend of straight and triplet within the track (e.g. a straight bass under a swung top line).

**Accent**

- <a id="ax-accent-on-beat"></a>`on-beat`, Emphasis on the main beats / downbeats, a grounded, even feel.
- <a id="ax-accent-off-beat"></a>`off-beat`, Emphasis on the 'and' between beats, the lifting swing of jazz ride playing.
- <a id="ax-accent-backbeat"></a>`backbeat`, Emphasis on beats 2 and 4, the snare-driven feel of blues, R&B, rock'n'roll and rockabilly.
- <a id="ax-accent-clave"></a>`clave`, Emphasis follows the Afro-Cuban/Brazilian clave, a fixed five-stroke, two-bar key pattern the band locks to.
- <a id="ax-accent-none"></a>`none`, No fixed accent pattern, emphasis is even or left to the players.

_Generated from [`data/vocabulary/`](https://github.com/rokbjc/SocialDanceTaggingStandard/tree/HEAD/data/vocabulary) by `scripts/gen_vocab_docs.py`: do not hand-edit; edit `data/vocabulary/`, then re-run this._
