// Draws and plays the pattern of a rhythmic feel. The page holds the pattern in data-rhythm (scripts/gen_feel_pages.py);
// the picture and the sound both come from it, so they cannot differ. Without this script the page shows an image.
(function () {
  var LOOKAHEAD = 0.15, TIMER_MS = 25, FADE = 0.02;
  var STRUM = 0.007;   // seconds from one string to the next
  var SOUNDS = new URL('../audio/instruments/', document.currentScript.src);
  var audio = null, output = null, playing = null, strings = {}, listing = null, takes = null, recordings = {};

  function context() {
    audio = audio || new AudioContext();
    return audio;
  }

  // How loud each instrument is in a band; the recordings themselves differ (scripts/rhythm-sounds.mts measures them).
  var BAND = {
    kick: 0.3, snare: 0.2, rim: 0.14, hat: 0.07, foothat: 0.08, openhat: 0.08, ride: 0.07, brush: 0.12, clap: 0.2,
    tambourine: 0.08, tambourinesnare: 0.18, shaker: 0.05, guiro: 0.08, washboard: 0.07, guira: 0.07, cowbell: 0.09,
    clave: 0.12, woodblock: 0.1, bongo: 0.15, lowbongo: 0.18, tamborim: 0.13, conga: 0.18, lowconga: 0.2, tambora: 0.25,
    surdo: 0.3, slap: 0.15, bass: 0.26, bassguitar: 0.24, tuba: 0.24, piano: 0.17, horns: 0.15, violins: 0.12, bandoneon: 0.12,
  };
  var CLICKS = { click: [0.35, 1000], clickFirst: [0.45, 1500] };
  // voice: [lowest Hz, highest Hz, longest seconds, the tones that its body makes louder: [Hz, dB]]
  var STRINGS = {
    guitar: [90, 16000, 1.2, [[210, 4], [1100, 5]]],
    electricguitar: [80, 3800, 1.2, [[400, 3], [2200, 4]]],
    banjo: [250, 16000, 0.35, [[700, 6], [2800, 6]]],
  };

  function envelope(peak, at, seconds) {
    var gain = audio.createGain();
    gain.gain.setValueAtTime(peak, at);
    gain.gain.exponentialRampToValueAtTime(0.001, at + seconds);
    gain.connect(output);
    return gain;
  }

  function answered(answer) {
    if (!answer.ok) throw new Error(answer.url + ': HTTP ' + answer.status);
    return answer;
  }

  function take(voice, loud, note) {
    return takes[voice].filter(function (one) { return one.loud === undefined || one.loud === loud; })
      .reduce(function (best, one) { return Math.abs(one.note - note) < Math.abs(best.note - note) ? one : best; });
  }

  // An MP3 starts with a short silence, which would play every stroke late.
  function attack(buffer) {
    var data = buffer.getChannelData(0), first = data.findIndex(function (value) { return Math.abs(value) > 0.03; });
    return Math.max(0, first / buffer.sampleRate - 0.002);
  }

  function record(file) {
    recordings[file] = recordings[file] || fetch(new URL(file, SOUNDS), { signal: AbortSignal.timeout(20000) })
      .then(function (answer) { return answered(answer).arrayBuffer(); })
      .then(function (bytes) { return audio.decodeAudioData(bytes); })
      .then(function (buffer) { return recordings[file] = { buffer: buffer, from: attack(buffer) }; })
      .catch(function (error) {
        delete recordings[file];   // The next click tries again.
        throw error;
      });
    return recordings[file];
  }

  function load(rhythm) {
    listing = listing || fetch(new URL('index.json', SOUNDS), { signal: AbortSignal.timeout(20000) })
      .then(function (answer) { return answered(answer).json(); })
      .then(function (found) { takes = found; })
      .catch(function (error) {
        listing = null;
        throw error;
      });
    return listing.then(function () {
      var files = new Set();
      rhythm.lanes.forEach(function (lane) {
        if (STRINGS[lane.voice]) return;
        lane.strokes.forEach(function (stroke) {
          (stroke.notes.length ? stroke.notes : [0]).forEach(function (note) { files.add(take(lane.voice, stroke.loud, note).file); });
        });
      });
      return Promise.all(Array.from(files, record));
    });
  }

  function frequency(note) {
    return 440 * Math.pow(2, (note - 69) / 12);
  }

  // Karplus-Strong: a burst of noise runs around a loop as long as one swing of the string and loses its high tones first.
  function pluckedString(note) {
    if (strings[note]) return strings[note];
    var period = audio.sampleRate / frequency(note), loop = Math.floor(period - 0.5), part = period - 0.5 - loop;
    var buffer = audio.createBuffer(1, Math.ceil(audio.sampleRate * 1.3), audio.sampleRate), data = buffer.getChannelData(0);
    var pick = Math.round(loop * 0.15), burst = [], mean = 0, peak = 0, i;
    for (i = 0; i < loop + 2; i++) burst[i] = Math.random() * 2 - 1;
    for (i = 0; i < loop + 2; i++) {
      data[i] = burst[i] - burst[(i + pick) % (loop + 2)];
      mean += data[i] / (loop + 2);
    }
    for (i = 0; i < loop + 2; i++) data[i] -= mean;
    for (; i < data.length; i++) {
      var here = data[i - loop] + part * (data[i - loop - 1] - data[i - loop]);
      var before = data[i - loop - 1] + part * (data[i - loop - 2] - data[i - loop - 1]);
      data[i] = 0.4975 * (here + before);
    }
    for (i = 0; i < data.length; i++) peak = Math.max(peak, Math.abs(data[i]));
    for (i = 0; i < data.length; i++) data[i] /= peak;
    return strings[note] = buffer;
  }

  function filter(type, hz, gain) {
    var made = audio.createBiquadFilter();
    made.type = type;
    made.frequency.value = hz;
    made.gain.value = gain;
    return made;
  }

  function strum(voice, notes, at, strength, seconds) {
    var string = STRINGS[voice], length = Math.min(seconds, string[2]);
    notes.forEach(function (note, i) {
      var start = at + i * STRUM, source = audio.createBufferSource();
      source.buffer = pluckedString(note);
      string[3].reduce(function (from, body) { return from.connect(filter('peaking', body[0], body[1])); },
        source.connect(filter('highpass', string[0], 0)).connect(filter('lowpass', string[1], 0)))
        .connect(envelope(0.5 * strength / Math.sqrt(notes.length), start, length));
      source.start(start);
      source.stop(start + length);
    });
  }

  function click(voice, at) {
    var tone = audio.createOscillator();
    tone.type = 'square';
    tone.frequency.value = CLICKS[voice][1];
    tone.connect(envelope(CLICKS[voice][0], at, 0.05));
    tone.start(at);
    tone.stop(at + 0.05);
  }

  function playTake(one, peak, at, rate, seconds) {
    var source = audio.createBufferSource(), gain = audio.createGain(), found = recordings[one.file];
    source.buffer = found.buffer;
    source.playbackRate.value = rate;
    gain.gain.setValueAtTime(peak, at);
    source.connect(gain).connect(output);
    source.start(at, found.from);
    if (seconds) {   // The player lets go of the note.
      gain.gain.setValueAtTime(peak, at + seconds);
      gain.gain.linearRampToValueAtTime(0, at + seconds + 0.06);
      source.stop(at + seconds + 0.06);
    }
  }

  function sound(voice, at, loud, notes, seconds) {
    var strength = loud ? 1 : 0.45, length = Math.max(0.12, Math.min(seconds * 0.95, 1.2));
    if (CLICKS[voice]) {
      click(voice, at);
      return;
    }
    if (STRINGS[voice]) {
      strum(voice, notes, at, strength, length);
      return;
    }
    if (!notes.length) {
      var hit = take(voice, loud, 0);
      playTake(hit, BAND[voice] / hit.level * strength, at, 1, 0);
      return;
    }
    notes.forEach(function (note) {
      var one = take(voice, loud, note);
      playTake(one, BAND[voice] / one.level * strength / Math.sqrt(notes.length), at, Math.pow(2, (note - one.note) / 12), length);
    });
  }

  function stop() {
    if (!playing) return;
    playing.clear();
    var isLoading = playing.isLoading;
    clearInterval(playing.timer);
    cancelAnimationFrame(playing.frame);
    playing = null;
    if (isLoading) {
      audio.suspend();
      return;
    }
    var stopped = output;
    stopped.gain.setValueAtTime(1, audio.currentTime);
    stopped.gain.linearRampToValueAtTime(0, audio.currentTime + FADE);
    setTimeout(function () {
      stopped.disconnect();
      if (!playing) audio.suspend();
    }, 5 * FADE * 1000);
  }

  function add(parent, tag, className, text) {
    var element = document.createElement(tag);
    if (className) element.className = className;
    if (text) element.textContent = text;
    parent.append(element);
    return element;
  }

  function choice(parent, type, text, checked, group) {
    var label = add(parent, 'label'), input = add(label, 'input');
    input.type = type;
    input.checked = checked;
    if (group) input.name = group;
    label.append(' ' + text);
    return input;
  }

  function spoken(rhythm) {
    return rhythm.lanes.map(function (lane) {
      return lane.name + (lane.key ? ', makes the feel' : '') + ': ' + lane.strokes.map(function (stroke) {
        var beat = Math.floor(stroke.step / rhythm.stepsPerBeat) + 1;
        return (stroke.step % rhythm.stepsPerBeat ? 'after ' : '') + beat;
      }).join(', ');
    }).join('. ') + '.';
  }

  function build(root, index) {
    var rhythm = JSON.parse(root.dataset.rhythm);
    var steps = rhythm.beats * rhythm.stepsPerBeat;
    var percent = function (step) { return 100 * step / steps + '%'; };
    var bars = [];
    root.textContent = '';

    // Three rows: what to do, how fast, and what to hear.
    var controls = add(root, 'div', 'sdts-rhythm__controls');
    var actions = add(controls, 'div', 'sdts-rhythm__row sdts-rhythm__actions');
    var play = add(actions, 'button', 'md-button md-button--primary', '▶ Play');
    play.type = 'button';
    var tryIt = add(actions, 'button', 'md-button', '🎯 Try it yourself ');
    add(tryIt, 'kbd', 'sdts-key', 'T');
    tryIt.type = 'button';
    tryIt.setAttribute('aria-haspopup', 'dialog');
    var pace = add(controls, 'div', 'sdts-rhythm__row');
    var tempoLabel = add(pace, 'label', 'sdts-rhythm__tempo');
    add(tempoLabel, 'span', 'sdts-rhythm__caption', 'Tempo');
    var tempo = add(tempoLabel, 'input');
    tempo.type = 'range';
    tempo.min = 40;
    tempo.max = 300;
    tempo.value = rhythm.bpm;
    var shown = add(tempoLabel, 'output', '', rhythm.bpm + ' BPM');
    tempo.oninput = function () { shown.textContent = tempo.value + ' BPM'; };
    var metronome = choice(pace, 'checkbox', '', false);
    metronome.setAttribute('aria-label', 'Metronome');
    metronome.parentElement.className = 'sdts-rhythm__toggle';
    metronome.parentElement.title = 'Metronome: a click on every beat, higher on the first beat of a bar.';
    var icon = document.createElement('span');
    icon.className = 'sdts-rhythm__metronome';
    metronome.after(icon);

    var onlyFeel = null;
    if (rhythm.lanes.some(function (lane) { return !lane.key; })) {
      var what = add(controls, 'div', 'sdts-rhythm__row sdts-rhythm__what');
      what.setAttribute('role', 'group');
      what.setAttribute('aria-label', 'Choose what you hear');
      add(what, 'span', 'sdts-rhythm__caption', 'Hear');
      onlyFeel = choice(what, 'radio', 'the feel', true, 'sdts-rhythm-' + index);
      choice(what, 'radio', 'with backing', false, 'sdts-rhythm-' + index);
      what.onchange = function () { root.classList.toggle('sdts-rhythm--feel', onlyFeel.checked); };
      root.classList.add('sdts-rhythm--feel');
    }

    var roll = add(add(root, 'div', 'sdts-rhythm__scroll'), 'div', 'sdts-rhythm__roll');
    roll.setAttribute('role', 'img');
    roll.setAttribute('aria-label', 'Strokes by beat. ' + spoken(rhythm));
    var lines = add(roll, 'div', 'sdts-rhythm__lines');
    add(roll, 'div');
    var counts = add(roll, 'div', 'sdts-rhythm__counts');
    for (var beat = 0; beat < rhythm.beats; beat++) {
      var inBar = beat % rhythm.beatsPerBar, left = percent(beat * rhythm.stepsPerBeat);
      add(counts, 'span', '', String(inBar + 1)).style.left = left;
      add(lines, 'i', inBar ? '' : 'sdts-rhythm__first').style.left = left;
    }
    rhythm.lanes.forEach(function (lane) {
      var name = add(roll, 'div', 'sdts-rhythm__name', lane.name);
      add(name, 'small', '', lane.role);
      var track = add(roll, 'div', 'sdts-rhythm__track');
      lane.strokes.forEach(function (stroke) {
        var bar = add(track, 'span', 'sdts-rhythm__stroke' + (lane.key ? ' sdts-rhythm__key' : '')
          + (stroke.loud ? ' sdts-rhythm__loud' : ''), stroke.word);
        bar.style.left = percent(stroke.step);
        bar.style.width = percent(stroke.length);
        bars.push({ from: stroke.step, to: stroke.step + stroke.length, element: bar });
      });
    });
    var head = add(lines, 'b');

    function clear() {
      bars.forEach(function (bar) { bar.element.classList.remove('sdts-rhythm__on'); });
      head.style.display = 'none';
      play.textContent = '▶ Play';
    }

    function mark(position) {
      bars.forEach(function (bar) {
        bar.element.classList.toggle('sdts-rhythm__on', position >= bar.from && position < bar.to);
      });
      head.style.display = 'block';
      head.style.left = percent(position);
    }

    // With a game (sdts-game.js), the player leaves out the instruments of the reader, counts in and ends by itself.
    function heardTime() {
      return audio.currentTime - (audio.outputLatency || 0);
    }

    function start(me, game) {
      var limiter = audio.createDynamicsCompressor(), volume = audio.createGain();
      volume.gain.value = 0.85;   // The limiter lets short peaks through; this keeps them below full scale.
      output = audio.createGain();
      output.connect(limiter).connect(volume).connect(audio.destination);
      var step = game ? -game.lead : 0, end = game ? game.steps : Infinity, next = audio.currentTime + 0.08, queue = [], current = null;
      me.isLoading = false;
      var pace = function () { return 60 / (game ? game.tempo : tempo.value) / rhythm.stepsPerBeat; };
      if (game) game.begin(next + game.lead * pace(), pace());
      function heardLanes() {
        // A game has the whole band behind the reader, whatever "Choose what you hear" says.
        return rhythm.lanes.filter(function (lane) { return game ? !game.lanes.includes(lane) : lane.key || !onlyFeel.checked; });
      }
      me.timer = setInterval(function () {
        if (step < end && next < audio.currentTime) {   // A throttled background tab must not play the missed steps at once.
          if (game) game.delay(audio.currentTime - next);
          next = audio.currentTime;
        }
        while (next < audio.currentTime + LOOKAHEAD && step < end) {
          var stepSeconds = pace();
          var place = (step + steps * rhythm.beatsPerBar) % steps, lanes = heardLanes();
          if (step >= 0) {
            lanes.forEach(function (lane) {
              lane.strokes.forEach(function (stroke) {
                if (stroke.step === place) sound(lane.voice, next, stroke.loud, stroke.notes, stroke.length * stepSeconds);
              });
            });
          }
          var isClicked = game ? step < 0 || !lanes.length : metronome.checked;   // a game clicks to count in, or when alone
          if (isClicked && step % rhythm.stepsPerBeat === 0) {
            sound(step % (rhythm.beatsPerBar * rhythm.stepsPerBeat) ? 'click' : 'clickFirst', next, true, [], 0);
          }
          queue.push([next, step < 0 ? step : place, stepSeconds]);
          step = game ? step + 1 : place + 1;
          next += stepSeconds;
        }
      }, TIMER_MS);
      (function draw() {
        var heard = heardTime();
        while (queue.length && queue[0][0] <= heard) current = queue.shift();
        if (game) {
          var beatsLeft = current && current[1] < 0 ? Math.ceil(-current[1] / rhythm.stepsPerBeat) : 0;
          if (game.frame(heard, beatsLeft, step === end && heard > next + game.tail)) return;
        } else if (current) {
          mark(current[1] + Math.min((heard - current[0]) / current[2], 0.999));
        }
        me.frame = requestAnimationFrame(draw);
      })();
    }

    // One sound at a time on the whole page. What ends it, another click or another player, calls ended.
    function begin(button, ended, ready) {
      stop();
      context().resume();
      var me = playing = { clear: ended, isLoading: true };
      button.textContent = 'Loading…';
      load(rhythm).then(function () {
        if (playing !== me) return;
        button.textContent = '■ Stop';
        ready(me);
      }, function (error) {
        console.error('The sounds of the rhythm did not load.', error);
        if (window.sdtsCount) window.sdtsCount('rhythm: load error', { rhythm: rhythm.name, error: String(error).slice(0, 100) });
        if (playing !== me) return;
        stop();
        button.textContent = 'No sound. Try again';
      });
    }

    play.onclick = function () {
      if (playing && playing.clear === clear) {
        stop();
        return;
      }
      begin(play, clear, function (me) { start(me, null); });
      if (window.sdtsCount) window.sdtsCount('rhythm: play', { rhythm: rhythm.name });
    };
    clear();

    window.sdtsGame({
      root: root,
      rhythm: rhythm,
      begin: begin,
      start: start,
      stop: stop,
      heard: heardTime,
      sound: function (lane, stroke, seconds) { sound(lane.voice, audio.currentTime, stroke.loud, stroke.notes, seconds); },
      // Between two rounds of a game: the sounds ring out, and the page still counts as playing.
      hold: function (ended) {
        var rung = output;
        clearInterval(playing.timer);
        cancelAnimationFrame(playing.frame);
        setTimeout(function () { rung.disconnect(); }, 1500);
        return playing = { clear: ended };
      },
      // Ends such a pause; false when something else has ended it before.
      release: function (pause) {
        if (pause && playing !== pause) return false;
        playing = null;
        return true;
      },
    }, tryIt);
  }

  // On a phone the player starts below the first screen: a button under the title says so and leads there.
  function pointDown(player) {
    var title = document.querySelector('.md-content__inner h1');
    if (!title) return;
    var cue = document.createElement('button');
    cue.type = 'button';
    cue.className = 'md-button sdts-jump';
    cue.textContent = '▶ Listen and play ↓';
    cue.onclick = function () { player.scrollIntoView({ behavior: 'smooth', block: 'start' }); };
    title.after(cue);
  }

  document.addEventListener('DOMContentLoaded', function () {
    var players = document.querySelectorAll('.sdts-rhythm');
    players.forEach(build);
    if (players.length === 1) pointDown(players[0]);
  });
})();
