// Makes the sounds of the rhythm player (docs/audio/instruments/) from recordings of real instruments in the public domain
// (CC0). Run by hand after a change of the list below: node scripts/rhythm-sounds.mts. Needs Node 24 and ffmpeg on PATH.
import { spawn } from "node:child_process";
import { createHash } from "node:crypto";
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { join, resolve } from "node:path";
import { buffer, text } from "node:stream/consumers";

const ROOT = resolve(import.meta.dirname, "..");
const CACHE = join(ROOT, ".temp", "rhythm-sounds");
const OUT = join(ROOT, "docs", "audio", "instruments");
const RATE = 44100;
const AT_ONCE = 6;

// Library -> repository and commit, so that a later run reads the same recordings.
const LIBRARIES = {
  meatbass: "sfzinstruments/karoryfer.meatbass/ac9e859564bda286ab5ec672d00ff1aa2fef2895/Samples/pizz/",
  drums: "sfzinstruments/virtuosity_drums/9f04cf9a734527edfbb0a4eee1f674e45bbf71bc/Samples/",
  brushes: "sfzinstruments/karoryfer.swirly-drums/c40dafe0011cb2e54c0c220ff0fa308a11fc60f5/Samples/snare_main/",
  growlybass: "sfzinstruments/karoryfer.growlybass/4f483268fc66b5a6d5781d421c0d11b8d08d3fc6/sustain/",
  vsco: "sgossner/VSCO-2-CE/440300901dfe9275fd84e0b7763af1f8443ae62e/",
  vcsl: "sgossner/VCSL/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/",
} as const;

type Library = keyof typeof LIBRARIES;
type Take = readonly [library: Library, path: string];
type Sound = {
  readonly voice: string;
  /** The recordings; several are played together. */
  readonly takes: readonly Take[];
  readonly seconds: number;
  /** Which strokes use it. Without it all strokes of the voice do. */
  readonly loud?: boolean;
  /** Plays the recording faster and so higher, for a smaller drum of the same kind. */
  readonly speed?: number;
  /** The MIDI note that is played on the recording. */
  readonly note?: number;
};

function strokes(voice: string, seconds: number, loud: Take | readonly Take[], soft: Take | readonly Take[]): Sound[] {
  const takes = (one: Take | readonly Take[]): readonly Take[] => (typeof one[0] === "string" ? [one as Take] : (one as readonly Take[]));
  return [{ voice, seconds, takes: takes(loud), loud: true }, { voice, seconds, takes: takes(soft), loud: false }];
}

function notes(voice: string, seconds: number, library: Library, path: (name: string) => string, played: Record<string, number>): Sound[] {
  return Object.entries(played).map(([name, note]) => ({ voice, seconds, note, takes: [[library, path(name)]] }));
}

const KIT = "mid/";
const PERCUSSION = "perc/mid/";
const TAMBOURINE = "Idiophones/Struck Idiophones/Tambourine 1/Tamb1_Hit";

const SOUNDS: readonly Sound[] = [
  ...strokes("kick", 0.45, ["drums", `${KIT}kick/mid_kick_snoff_vl3_rr1.flac`], ["drums", `${KIT}kick/mid_kick_snoff_vl1_rr1.flac`]),
  ...strokes("snare", 0.35, ["drums", `${KIT}snare/mid_snare_center_vl26.flac`], ["drums", `${KIT}snare/mid_snare_center_vl9.flac`]),
  ...strokes("rim", 0.25, ["drums", `${KIT}snare/mid_snare_crossstick_vl4.flac`], ["drums", `${KIT}snare/mid_snare_crossstick_vl2.flac`]),
  ...strokes("hat", 0.18, ["drums", `${KIT}hh/mid_hh_closed_vl3_rr1.flac`], ["drums", `${KIT}hh/mid_hh_closed_vl1_rr1.flac`]),
  ...strokes("foothat", 0.25, ["drums", `${KIT}hh/mid_hh_pedal_vl3_rr1.flac`], ["drums", `${KIT}hh/mid_hh_pedal_vl2_rr1.flac`]),
  ...strokes("openhat", 0.35, ["drums", `${KIT}hh/mid_hh_open_vl2_rr1.flac`], ["drums", `${KIT}hh/mid_hh_closed_vl2_rr1.flac`]),
  ...strokes("ride", 1.4, ["drums", `${KIT}ride/mid_ride_ride_vl2_rr1.flac`], ["drums", `${KIT}ride/mid_ride_ride_vl1_rr2.flac`]),
  ...strokes("tambora", 0.45, ["drums", `${KIT}ltom/mid_ltom_center_vl8.flac`], ["drums", `${KIT}ltom/mid_ltom_center_vl4.flac`]),
  ...strokes("brush", 0.3, ["brushes", "snare_hit_vl9_rr1_top.wav"], ["brushes", "snare_hit_vl5_rr1_top.wav"]),
  ...strokes("clap", 0.35, [["drums", `${KIT}snare/mid_snare_center_vl26.flac`], ["vcsl", "Idiophones/Struck Idiophones/Claps/Clap_rr1.wav"]],
    [["drums", `${KIT}snare/mid_snare_center_vl9.flac`], ["vcsl", "Idiophones/Struck Idiophones/Claps/Clap_rr2.wav"]]),
  ...strokes("tambourine", 0.35, ["vcsl", `${TAMBOURINE}_v2_rr1_Mid.wav`], ["vcsl", `${TAMBOURINE}_v1_rr1_Mid.wav`]),
  ...strokes("tambourinesnare", 0.35, [["drums", `${KIT}snare/mid_snare_center_vl22.flac`], ["vcsl", `${TAMBOURINE}_v2_rr1_Mid.wav`]],
    [["drums", `${KIT}snare/mid_snare_center_vl9.flac`], ["vcsl", `${TAMBOURINE}_v1_rr1_Mid.wav`]]),
  ...strokes("shaker", 0.2, ["drums", `${PERCUSSION}shaker/LShaker_Shake1D_rr1_Mid.wav`], ["drums", `${PERCUSSION}shaker/LShaker_Shake1U_rr1_Mid.wav`]),
  ...strokes("guiro", 0.45, ["drums", `${PERCUSSION}guiro/Guiro_Med_rr1_Mid.wav`], ["drums", `${PERCUSSION}guiro/Guiro_Fast_rr1_Mid.wav`]),
  ...strokes("washboard", 0.2, ["drums", `${PERCUSSION}guiro/Guiro_Fast_rr3_Mid.wav`], ["drums", `${PERCUSSION}guiro/Guiro_Fast_rr5_Mid.wav`]),
  ...strokes("guira", 0.2, ["drums", `${PERCUSSION}cabasa/Cabasa1_Rub_v2_rr1_Mid.wav`], ["drums", `${PERCUSSION}cabasa/Cabasa1_Rub_v1_rr1_Mid.wav`]),
  ...strokes("cowbell", 0.3, ["drums", `${PERCUSSION}cowbell/Cowbell1_Normal_v2_rr1_Mid.wav`], ["drums", `${PERCUSSION}cowbell/Cowbell1_Normal_v1_rr1_Mid.wav`]),
  ...strokes("clave", 0.25, ["drums", `${PERCUSSION}claves/Claves1_Hit_v2_rr1_Mid.wav`], ["drums", `${PERCUSSION}claves/Claves1_Hit_v1_rr1_Mid.wav`]),
  ...strokes("woodblock", 0.2, ["drums", "perc/oh/woodblock/woodblock_hi_vl4_rr1.wav"], ["drums", "perc/oh/woodblock/woodblock_lo_vl2_rr1.wav"]),
  ...strokes("bongo", 0.3, ["drums", `${PERCUSSION}bongoh/BongoH_Hit1_v3_rr1_Mid.wav`], ["drums", `${PERCUSSION}bongoh/BongoH_Hit1_v1_rr1_Mid.wav`]),
  ...strokes("tamborim", 0.2, ["drums", `${PERCUSSION}bongoh/BongoH_Hit1_v3_rr2_Mid.wav`], ["drums", `${PERCUSSION}bongoh/BongoH_Hit1_v1_rr2_Mid.wav`])
    .map((sound) => ({ ...sound, speed: 1.5 })),
  ...strokes("lowbongo", 0.35, ["drums", `${PERCUSSION}bongol/BongoL_Hit1_v3_rr1_Mid.wav`], ["drums", `${PERCUSSION}bongol/BongoL_Hit1_v1_rr1_Mid.wav`]),
  ...strokes("conga", 0.4, ["drums", `${PERCUSSION}conga/Conga_22_HitN_101_127_rr1_Mid.wav`], ["drums", `${PERCUSSION}conga/Conga_17_HitHM1_1_70_rr1_Mid.wav`]),
  ...strokes("lowconga", 0.45, ["drums", `${PERCUSSION}tumba/Tumba_24_HitN_101_127_rr1_Mid.wav`], ["drums", `${PERCUSSION}tumba/Tumba_24_HitN_41_70_rr1_Mid.wav`]),
  ...strokes("surdo", 0.7, ["vsco", "VSCO 1 Percussion/drums/bass/bdrum_f_1.wav"], ["vsco", "VSCO 1 Percussion/drums/bass/bdrum_muted_mp_1.wav"]),
  ...strokes("slap", 0.15, ["meatbass", "perc1_rr1.wav"], ["meatbass", "perc2_rr1.wav"]),
  ...notes("bass", 1.3, "meatbass", (name) => `${name}_vl3_rr${name === "gb2" ? 2 : 1}.wav`, { c2: 36, eb2: 39, gb2: 42, a2: 45, c3: 48, eb3: 51, gb3: 54, a3: 57 }),
  ...notes("bassguitar", 1.2, "growlybass", (name) => `${name}_f_rr1.wav`, { eb3: 39, gb3: 42, a3: 45, c4: 48, eb4: 51, gb4: 54, a4: 57 }),
  ...notes("tuba", 0.7, "vsco", (name) => `Brass/Tuba/sus/Tuba3_sus_${name}_v2_rr1_Mid.wav`, { "D#1": 39, F1: 41, "A#1": 46 }),
  ...notes("piano", 1.3, "vcsl", (name) => `Chordophones/Zithers/Upright Piano, Knight/Sustains/Player_vl2_rr1_${name}.wav`,
    { G0: 31, "C#1": 37, F1: 41, A1: 45, "C#2": 49, F2: 53, A2: 57, "C#3": 61, F3: 65, A3: 69, "C#4": 73, F4: 77, A4: 81 }),
  ...notes("horns", 0.5, "vsco", (name) => `Brass/Trumpet/stac/Sum_SHTrumpet_stac_${name}_v2_rr1.wav`, { C3: 60, "D#3": 63, "A#3": 70 }),
  ...notes("violins", 0.4, "vsco", (name) => `Strings/Violin Section/Spic/VlnEns_Spic_${name}_v2_rr1.wav`, { B2: 59, D3: 62, "F#3": 66 }),
  ...notes("bandoneon", 0.9, "vcsl", (name) => `Aerophones/Free Aerophones/Harmonica-Hohner-Super64/Sustains/Normal/Hohner-Super64_Normal _${name}.wav`, { G3: 67, C4: 72 }),
];

async function ffmpeg(args: readonly string[], input?: Buffer): Promise<Buffer> {
  const child = spawn("ffmpeg", ["-v", "error", ...args], { signal: AbortSignal.timeout(60_000) });
  const ended = new Promise<number | null>((done, fail) => child.once("error", fail).once("close", done));
  child.stdin.on("error", () => {});   // ffmpeg may close its input early; its exit code tells whether that was a failure.
  child.stdin.end(input);
  const [output, problem, code] = await Promise.all([buffer(child.stdout), text(child.stderr), ended]);
  if (code !== 0) throw new Error(`ffmpeg failed: ${problem.trim().split("\n").at(-1)}`);
  return output;
}

async function download([library, path]: Take): Promise<string> {
  const address = LIBRARIES[library] + path;
  const file = join(CACHE, `${createHash("sha256").update(address).digest("hex").slice(0, 16)}.${path.split(".").at(-1)}`);
  if (existsSync(file)) return file;
  const url = `https://raw.githubusercontent.com/${address.split("/").map(encodeURIComponent).join("/")}`;
  const answer = await fetch(url, { signal: AbortSignal.timeout(60_000) });
  if (!answer.ok) throw new Error(`${url}: HTTP ${answer.status}`);
  writeFileSync(file, Buffer.from(await answer.arrayBuffer()));
  return file;
}

async function decode(file: string): Promise<Float32Array> {
  const raw = await ffmpeg(["-i", file, "-ac", "1", "-ar", String(RATE), "-f", "f32le", "-"]);
  return new Float32Array(raw.buffer.slice(raw.byteOffset, raw.byteOffset + raw.byteLength));
}

const faster = (wave: Float32Array, speed: number): Float32Array =>
  speed === 1 ? wave : new Float32Array(Math.floor(wave.length / speed)).map((_, i) => wave[Math.floor(i * speed)]!);

const peakOf = (wave: Float32Array): number => wave.reduce((peak, value) => Math.max(peak, Math.abs(value)), 0);

/** The recording from its first audible moment, at full scale. */
function fromAttack(wave: Float32Array): Float32Array {
  const peak = peakOf(wave);
  if (peak === 0) throw new Error("the recording is silent");
  const start = Math.max(0, wave.findIndex((value) => Math.abs(value) > peak * 0.03) - Math.round(RATE * 0.002));
  return wave.subarray(start).map((value) => value / peak);
}

function mixed(waves: readonly Float32Array[], seconds: number): Float32Array {
  const length = Math.min(Math.round(seconds * RATE), Math.max(...waves.map((wave) => wave.length)));
  const sum = new Float32Array(length).map((_, i) => waves.reduce((total, wave) => total + (wave[i] ?? 0), 0));
  const peak = peakOf(sum), fade = Math.round(length * 0.3);
  return sum.map((value, i) => (0.9 * value * Math.min(1, (length - i) / fade)) / peak);
}

/** The loudest 50 ms, which the player uses to balance the instruments. */
function levelOf(wave: Float32Array): number {
  const size = Math.min(wave.length, Math.round(RATE * 0.05));
  let level = 0;
  for (let from = 0; from + size <= wave.length; from += Math.round(size / 4)) {
    level = Math.max(level, Math.sqrt(wave.subarray(from, from + size).reduce((sum, value) => sum + value * value, 0) / size));
  }
  return level;
}

/** How well the recording repeats itself after one swing of this MIDI note; 1 is a perfect repeat. */
function clarityOf(wave: Float32Array, note: number): number {
  const from = Math.round(RATE * 0.08), size = Math.min(Math.round(RATE * 0.2), Math.floor(wave.length / 2) - from);
  const lag = RATE / (440 * 2 ** ((note - 69) / 12)), whole = Math.floor(lag), part = lag - whole;
  let product = 0, first = 0, second = 0;
  for (let i = from; i < from + size; i++) {
    const later = wave[i + whole]! * (1 - part) + wave[i + whole + 1]! * part;
    product += wave[i]! * later;
    first += wave[i]! ** 2;
    second += later ** 2;
  }
  return product / Math.sqrt(first * second);
}

/** The MIDI note that sounds, at most a semitone from the expected one. */
function noteOf(wave: Float32Array, expected: number): { note: number; clarity: number } {
  let best = { note: expected, clarity: -1 };
  for (let note = expected - 1; note <= expected + 1; note += 0.02) {
    const clarity = clarityOf(wave, note);
    if (clarity > best.clarity) best = { note, clarity };
  }
  return best;
}

type Entry = { readonly file: string; readonly level: number; readonly loud?: boolean; readonly note?: number };

async function make(sound: Sound): Promise<{ entry: Entry; bytes: number }> {
  const stroke = sound.loud === undefined ? "" : sound.loud ? "-loud" : "-soft";
  const file = `${sound.voice}${sound.note === undefined ? "" : `-${sound.note}`}${stroke}.mp3`;
  const wave = mixed(await Promise.all(sound.takes.map(async (take) => fromAttack(faster(await decode(await download(take)), sound.speed ?? 1)))), sound.seconds);
  const mp3 = await ffmpeg(["-f", "f32le", "-ar", String(RATE), "-ac", "1", "-i", "-", "-map_metadata", "-1", "-c:a", "libmp3lame", "-b:a", "64k", "-f", "mp3", "-"],
    Buffer.from(wave.buffer, wave.byteOffset, wave.byteLength));
  const level = Number(levelOf(wave).toFixed(3));
  const entry: Entry = sound.note === undefined ? { file, level, loud: sound.loud } : { file, level, note: checkedNote(file, wave, sound.note) };
  writeFileSync(join(OUT, file), mp3);
  return { entry, bytes: mp3.length };
}

function checkedNote(file: string, wave: Float32Array, expected: number): number {
  const { note, clarity } = noteOf(wave, expected);
  // A sound an octave higher repeats after half a swing as well as after a whole one.
  const octave = clarityOf(wave, note + 12);
  if (clarity < 0.8 || Math.abs(note - expected) > 0.6 || octave > clarity - 0.02) {
    throw new Error(`${file}: expected note ${expected}, heard ${note.toFixed(2)} (clarity ${clarity.toFixed(2)}, an octave higher ${octave.toFixed(2)})`);
  }
  return Number(note.toFixed(2));
}

mkdirSync(CACHE, { recursive: true });
mkdirSync(OUT, { recursive: true });
const results: Awaited<ReturnType<typeof make>>[] = [];
const waiting = [...SOUNDS.entries()];
let finished = 0;
await Promise.all(Array.from({ length: AT_ONCE }, async () => {
  for (let next = waiting.shift(); next; next = waiting.shift()) {
    const [i, sound] = next;
    results[i] = await make(sound);
    const { entry, bytes } = results[i];
    console.log(`[${++finished}/${SOUNDS.length}] ${entry.file}: ${(bytes / 1024).toFixed(1)} KB, level ${entry.level}${entry.note === undefined ? "" : `, note ${entry.note}`}`);
  }
}));
const index: Record<string, Entry[]> = {};
for (const [i, sound] of SOUNDS.entries()) (index[sound.voice] ??= []).push(results[i]!.entry);
const bytes = results.reduce((sum, result) => sum + result.bytes, 0);
const made = new Set(Object.values(index).flat().map((entry) => entry.file));
for (const old of readdirSync(OUT)) if (old.endsWith(".mp3") && !made.has(old)) rmSync(join(OUT, old));
writeFileSync(join(OUT, "index.json"), `${JSON.stringify(index, null, 1)}\n`);
console.log(`${made.size} sounds of ${Object.keys(index).length} instruments, ${Math.round(bytes / 1024)} KB`);
