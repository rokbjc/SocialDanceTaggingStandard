// Draws and plays the pattern of a rhythmic feel. The page holds the pattern in data-rhythm (scripts/gen_feel_pages.py);
// the picture and the sound both come from it, so they cannot differ. Without this script the page shows an image.
(function () {
  var LOOKAHEAD = 0.15, TIMER_MS = 25, FADE = 0.02;
  var STRUM = 0.007;   // seconds from one string to the next
  var audio = null, noise = null, output = null, playing = null, strings = {};

  function context() {
    if (audio) return audio;
    audio = new AudioContext();
    noise = audio.createBuffer(1, audio.sampleRate / 2, audio.sampleRate);
    noise.getChannelData(0).forEach(function (_, i, data) { data[i] = Math.random() * 2 - 1; });
    return audio;
  }

  // voice: [peak, seconds, [tone type, from Hz, to Hz, seconds] or null, [filter, Hz] of the noise or null]
  var DRUMS = {
    kick: [0.9, 0.22, ['sine', 130, 45, 0.22], null],
    snare: [0.5, 0.17, ['triangle', 210, 150, 0.1], ['highpass', 1400]],
    brush: [0.3, 0.14, null, ['bandpass', 3500]],
    rim: [0.4, 0.05, ['square', 900, 700, 0.03], ['highpass', 3000]],
    hat: [0.3, 0.05, null, ['highpass', 7500]],
    openhat: [0.28, 0.25, null, ['highpass', 7000]],
    ride: [0.25, 0.35, null, ['bandpass', 6500]],
    shaker: [0.25, 0.07, null, ['bandpass', 5500]],
    guiro: [0.3, 0.16, ['sawtooth', 90, 130, 0.14], ['bandpass', 4000]],
    cowbell: [0.3, 0.18, ['square', 560, 555, 0.16], null],
    clave: [0.5, 0.09, ['sine', 2400, 2350, 0.09], null],
    woodblock: [0.5, 0.08, ['sine', 1100, 1000, 0.08], null],
    clap: [0.45, 0.12, null, ['bandpass', 1600]],
    tambourine: [0.3, 0.14, null, ['highpass', 8500]],
    bongo: [0.45, 0.12, ['sine', 520, 460, 0.12], null],
    conga: [0.45, 0.2, ['sine', 330, 290, 0.2], null],
    surdo: [0.9, 0.4, ['sine', 85, 60, 0.4], null],
    tambora: [0.7, 0.25, ['sine', 150, 95, 0.25], ['lowpass', 900]],
    click: [0.35, 0.05, ['square', 1000, 970, 0.05], null],
    clickFirst: [0.45, 0.05, ['square', 1500, 1450, 0.05], null],
  };
  var PITCHED = { bass: ['triangle', 0.6], piano: ['triangle', 0.3] };
  var GUITAR_PEAK = 0.5;

  function envelope(peak, at, seconds) {
    var gain = audio.createGain();
    gain.gain.setValueAtTime(peak, at);
    gain.gain.exponentialRampToValueAtTime(0.001, at + seconds);
    gain.connect(output);
    return gain;
  }

  function tone(type, from, to, seconds, at, out) {
    var oscillator = audio.createOscillator();
    oscillator.type = type;
    oscillator.frequency.setValueAtTime(from, at);
    oscillator.frequency.exponentialRampToValueAtTime(to, at + seconds);
    oscillator.connect(out);
    oscillator.start(at);
    oscillator.stop(at + seconds);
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

  function strum(notes, at, strength, length) {
    notes.forEach(function (note, i) {
      var start = at + i * STRUM, source = audio.createBufferSource();
      source.buffer = pluckedString(note);
      // The two peaks stand for the wooden body: its air and the hard middle tones of a loud acoustic guitar.
      source.connect(filter('highpass', 90, 0)).connect(filter('peaking', 210, 4)).connect(filter('peaking', 1100, 5))
        .connect(envelope(GUITAR_PEAK * strength / Math.sqrt(notes.length), start, length));
      source.start(start);
      source.stop(start + length);
    });
  }

  function sound(voice, at, loud, notes, seconds) {
    var strength = loud ? 1 : 0.45, length = Math.max(0.12, Math.min(seconds * 0.95, 1.2));
    if (voice === 'guitar') {
      strum(notes, at, strength, length);
      return;
    }
    if (PITCHED[voice]) {
      notes.forEach(function (note) {
        var hz = frequency(note);
        var out = envelope(PITCHED[voice][1] * strength / Math.sqrt(notes.length), at, length);
        tone(PITCHED[voice][0], hz, hz * 0.995, length, at, out);
      });
      return;
    }
    var drum = DRUMS[voice], gain = envelope(drum[0] * strength, at, drum[1]);
    if (drum[2]) tone(drum[2][0], drum[2][1], drum[2][2], drum[2][3], at, gain);
    if (drum[3]) {
      var source = audio.createBufferSource();
      source.buffer = noise;
      source.connect(filter(drum[3][0], drum[3][1], 0)).connect(gain);
      source.start(at);
      source.stop(at + drum[1]);
    }
  }

  function stop() {
    if (!playing) return;
    clearInterval(playing.timer);
    cancelAnimationFrame(playing.frame);
    playing.clear();
    playing = null;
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

    var controls = add(root, 'div', 'sdts-rhythm__controls');
    var play = add(controls, 'button', 'md-button md-button--primary', '▶ Play');
    play.type = 'button';
    var tempoLabel = add(controls, 'label', '', 'Tempo ');
    var tempo = add(tempoLabel, 'input');
    tempo.type = 'range';
    tempo.min = 40;
    tempo.max = 300;
    tempo.value = rhythm.bpm;
    var shown = add(tempoLabel, 'output', '', rhythm.bpm + ' BPM');
    tempo.oninput = function () { shown.textContent = tempo.value + ' BPM'; };
    var metronome = choice(controls, 'checkbox', 'Metronome', false);
    metronome.parentElement.title = 'A click on every beat, higher on the first beat of a bar.';

    var onlyFeel = null;
    if (rhythm.lanes.some(function (lane) { return !lane.key; })) {
      var what = add(root, 'fieldset', 'sdts-rhythm__what');
      add(what, 'legend', '', 'Choose what you hear');
      onlyFeel = choice(what, 'radio', 'only what makes it ' + rhythm.name, true, 'sdts-rhythm-' + index);
      choice(what, 'radio', 'the rhythm as in a song', false, 'sdts-rhythm-' + index);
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

    function start() {
      stop();
      context().resume();
      output = audio.createGain();
      output.connect(audio.destination);
      var step = 0, next = audio.currentTime + 0.08, queue = [], current = null;
      var me = playing = { clear: clear };
      me.timer = setInterval(function () {
        if (next < audio.currentTime) next = audio.currentTime;   // A throttled background tab must not play the missed steps at once.
        while (next < audio.currentTime + LOOKAHEAD) {
          var stepSeconds = 60 / tempo.value / rhythm.stepsPerBeat;
          rhythm.lanes.forEach(function (lane) {
            if (!lane.key && onlyFeel.checked) return;
            lane.strokes.forEach(function (stroke) {
              if (stroke.step === step) sound(lane.voice, next, stroke.loud, stroke.notes, stroke.length * stepSeconds);
            });
          });
          if (metronome.checked && step % rhythm.stepsPerBeat === 0) {
            sound(step % (rhythm.beatsPerBar * rhythm.stepsPerBeat) ? 'click' : 'clickFirst', next, true);
          }
          queue.push([next, step, stepSeconds]);
          step = (step + 1) % steps;
          next += stepSeconds;
        }
      }, TIMER_MS);
      (function draw() {
        var heard = audio.currentTime - (audio.outputLatency || 0);
        while (queue.length && queue[0][0] <= heard) current = queue.shift();
        if (current) mark(current[1] + Math.min((heard - current[0]) / current[2], 0.999));
        me.frame = requestAnimationFrame(draw);
      })();
      play.textContent = '■ Stop';
    }

    play.onclick = function () {
      if (playing && playing.clear === clear) {
        stop();
        return;
      }
      start();
      if (window.sdtsCount) window.sdtsCount('rhythm: play', { rhythm: rhythm.name });
    };
    clear();
  }

  document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('.sdts-rhythm').forEach(build);
  });
})();
