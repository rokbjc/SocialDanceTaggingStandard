// GrooveCatch on the pages of rhythmic feels: the reader catches the strokes of two instruments as they fall.
// sdts-rhythm.js plays the sounds and hands each player of a page to window.sdtsGame.
(function () {
  // One key and one pad for each hand. F would open the search of the theme.
  var HANDS = [{ name: 'Left', code: 'KeyD', key: 'D' }, { name: 'Right', code: 'KeyK', key: 'K' }];
  var ROUND_BEATS = 16, FINGER_GAP = 0.15, WINDOW = 0.12, ON_TIME = 0.045, FALL = 2;   // the last four in seconds
  var PASS = 0.8, GUIDE_BEATS = 8;
  // The first time a rhythm is played, the game leads through these steps.
  var GUIDE = [
    { id: 'listen', name: 'Listen', hands: [], say: 'Watch and listen: a drop in the ring is a tap.' },
    { id: 'left', name: 'Left', hands: [0], say: 'Tap with your left hand.' },
    { id: 'right', name: 'Right', hands: [1], say: 'Now your right hand.' },
    { id: 'both', name: 'Together', hands: [0, 1], say: 'Both hands together.' },
  ];
  var STORE = 'sdts.game', HELPED = 'sdts.game.helped';
  var HELP = [
    'Two instruments are yours, the page plays the rest.',
    'Catch each drop in its ring: tap the field, or press D and K.',
    'No mouse needed: Space starts and goes on, the arrows pick the level, S skips the guide, H opens this help, Esc closes.',
    'Too fast? The game slows down and practises one hand at a time.',
    'A star for every level you pass with both hands.',
  ];
  // A level is a tempo: a share of the tempo of the song.
  var LEVELS = [{ id: 'easy', name: 'Easy', share: 0.7 }, { id: 'normal', name: 'Normal', share: 1 }, { id: 'hot', name: 'Hot', share: 1.2 }];

  function add(parent, tag, className, text) {
    var element = document.createElement(tag);
    if (className) element.className = className;
    if (text) element.textContent = text;
    parent.append(element);
    return element;
  }

  function button(parent, className, text) {
    var made = add(parent, 'button', className, text);
    made.type = 'button';
    return made;
  }

  // A button that names the key that presses it, drawn as that key.
  function keyed(made, text, key) {
    made.textContent = text + ' ';
    add(made, 'kbd', 'sdts-key' + (key === 'Space' ? ' sdts-key--space' : ''), key);
  }

  // The best results stay in the browser. A browser that keeps nothing still plays.
  function saved() {
    try {
      var found = JSON.parse(window.localStorage.getItem(STORE));
      return found && typeof found === 'object' ? found : {};
    } catch (error) {
      console.warn('The saved results of the game could not be read.', error);
      return {};
    }
  }

  function save(all) {
    try {
      window.localStorage.setItem(STORE, JSON.stringify(all));
    } catch (error) {
      console.warn('The results of the game could not be saved.', error);
    }
  }

  function wasHelped() {
    try {
      return window.localStorage.getItem(HELPED) === 'yes';
    } catch (error) {
      console.warn('The game could not read whether the help was shown.', error);
      return false;
    }
  }

  function setHelped() {
    try {
      window.localStorage.setItem(HELPED, 'yes');
    } catch (error) {
      console.warn('The game could not keep that the help was shown.', error);
    }
  }

  function stars(count, most) {
    return '★'.repeat(Math.min(count, most)) + '☆'.repeat(Math.max(most - count, 0));
  }

  // The shortest way from one stroke of the instrument to the next, in steps; the pattern repeats.
  function smallestGap(lane, steps) {
    return lane.strokes.reduce(function (gap, stroke, i) {
      var next = lane.strokes[i + 1] || { step: lane.strokes[0].step + steps };
      return Math.min(gap, next.step - stroke.step);
    }, steps);
  }

  window.sdtsGame = function (player, opener) {
    var rhythm = player.rhythm, steps = rhythm.beats * rhythm.stepsPerBeat;
    var mine = rhythm.lanes.filter(function (lane) { return lane.key; })
      .concat(rhythm.lanes.filter(function (lane) { return !lane.key; })).slice(0, 2);
    mine.sort(function (a, b) { return rhythm.lanes.indexOf(a) - rhythm.lanes.indexOf(b); });
    var standard = mine.slice();   // the two instruments that stars count for
    // done: rounds and seconds of the lessons on this page since the rhythm was last learned.
    var round = null, lesson = null, done = { rounds: 0, seconds: 0 };
    var visit = null;   // one stay in the window, counted when it ends
    var ate = false;   // the window used the last Space, so its release must not press the focused button
    var chosen = 'easy', waiting = null;   // waiting: the pause between two rounds, until the reader goes on

    var dialog = add(player.root, 'dialog', 'sdts-game');
    dialog.setAttribute('aria-label', 'GrooveCatch: ' + rhythm.name);
    var head = add(dialog, 'div', 'sdts-game__head');
    add(head, 'strong', '', 'GrooveCatch: ' + rhythm.name);
    var ask = button(head, 'sdts-game__ask', '?');
    ask.setAttribute('aria-label', 'How to play');
    var close = button(head, 'sdts-game__close', '✕');
    close.setAttribute('aria-label', 'Close the game');

    var progress = add(dialog, 'div', 'sdts-game__progress');
    var help = add(dialog, 'div', 'sdts-game__help');
    var rules = add(help, 'ul');
    HELP.forEach(function (rule) { add(rules, 'li', '', rule); });
    var forget = button(help, 'sdts-game__forget', 'Forget my results');
    var understood = button(help, 'md-button md-button--primary');
    keyed(understood, 'Got it', 'Space');

    var setup = add(dialog, 'div', 'sdts-game__setup');
    var selects = HANDS.map(function (hand, i) {
      var select = add(add(setup, 'label', '', hand.name + ' hand '), 'select');
      rhythm.lanes.forEach(function (lane, at) { add(select, 'option', '', lane.name).value = at; });
      select.onchange = function () {
        var chosen = rhythm.lanes[select.value];
        if (mine[1 - i] === chosen) mine[1 - i] = mine[i];
        mine[i] = chosen;
        showSetup();
        go.focus();
      };
      return select;
    });
    var levelBox = add(setup, 'div', 'sdts-game__levels');
    levelBox.setAttribute('role', 'group');
    levelBox.setAttribute('aria-label', 'Level');
    var levelNote = add(setup, 'p', 'sdts-game__note');
    var best = add(setup, 'p', 'sdts-game__best');

    var path = add(dialog, 'div', 'sdts-game__path');
    var chips = GUIDE.map(function (step, i) { return add(path, 'span', 'sdts-game__step', (i + 1) + ' ' + step.name); });
    var skip = button(path, 'sdts-game__skip');
    keyed(skip, 'Skip to both hands', 'S');
    var score = add(dialog, 'div', 'sdts-game__score');
    var points = add(score, 'strong');
    var combo = add(score, 'span');
    var message = add(dialog, 'div', 'sdts-game__message');
    message.setAttribute('role', 'status');

    var field = add(dialog, 'div', 'sdts-game__field');
    var count = add(field, 'strong', 'sdts-game__count');
    var lanes = HANDS.map(function (hand, i) {
      var lane = add(field, 'div', 'sdts-game__lane');
      var fall = add(lane, 'div', 'sdts-game__fall');
      var said = add(lane, 'strong', 'sdts-game__said');
      var pad = button(lane, 'sdts-game__pad');
      add(pad, 'kbd', '', hand.key);
      pad.onpointerdown = function (event) {
        event.preventDefault();
        tap(i, event.timeStamp, event.pointerType === 'mouse' ? 'mouse' : 'touch');
      };
      pad.oncontextmenu = function (event) { event.preventDefault(); };   // A long touch would open the menu of the phone.
      return { lane: lane, fall: fall, said: said, pad: pad, name: add(pad, 'span') };
    });
    add(field, 'div', 'sdts-game__listen', '👂 Listen');   // covers the pads while the page shows how it goes
    var go = button(dialog, 'md-button md-button--primary');
    keyed(go, '▶ Start', 'Space');
    var aside = button(dialog, 'sdts-game__aside');   // the other choice on the screen after a round or a level

    // One finger cannot follow every rhythm at the tempo of a song.
    function playable(pair) {
      var gap = Math.min(smallestGap(pair[0], steps), smallestGap(pair[1], steps));
      return Math.max(40, Math.floor(60 * gap / FINGER_GAP / rhythm.stepsPerBeat / 5) * 5);
    }

    // Round to the steps of the tempo slider of the page.
    function byFive(bpm) {
      return Math.max(40, Math.round(bpm / 5) * 5);
    }

    // The levels that two fingers can play with these instruments; a faster rhythm stops at what they can follow.
    function levels(pair) {
      var fastest = playable(pair || mine), normal = Math.min(rhythm.bpm, fastest);
      return LEVELS.map(function (level) {
        var tempo = level.share === 1 ? normal : Math.min(fastest, byFive(normal * level.share));
        return { id: level.id, name: level.name, tempo: tempo };
      }).filter(function (level) {
        return level.id === 'normal' || (level.id === 'easy' ? level.tempo < normal : level.tempo > normal);
      });
    }

    function level() {
      return levels().find(function (one) { return one.id === chosen; }) || levels().find(function (one) { return one.id === 'normal'; });
    }

    function showLevels(learned) {
      levelBox.textContent = '';
      levels().forEach(function (one) {
        var isChosen = one.id === level().id;
        var pick = button(levelBox, 'sdts-game__level' + (isChosen ? ' sdts-game__level--chosen' : ''));
        pick.setAttribute('aria-pressed', String(isChosen));
        add(pick, 'strong', '', one.name + (learned.includes(one.id) ? ' ★' : ''));
        add(pick, 'small', '', one.tempo + ' BPM');
        pick.onclick = function () {
          chosen = one.id;
          showSetup();
          go.focus();   // The buttons of the levels are made anew, and Space must still reach the window.
        };
      });
      levelNote.textContent = rhythm.bpm > playable(mine)
        ? 'Song: ' + rhythm.bpm + ' BPM. One finger stops at ' + playable(mine) + '.' : '';
    }

    function record() {
      return Object.assign({ score: 0, levels: [], learned: false, guided: false }, saved()[rhythm.name]);
    }

    function write(changes) {
      var all = saved();
      all[rhythm.name] = Object.assign(record(), changes);
      save(all);
    }

    function isStandard() {
      return standard.every(function (lane) { return mine.includes(lane); });
    }

    function starsHere() {
      return stars(record().levels.length, levels(standard).length);   // stars are earned with the standard pair
    }

    function showSetup() {
      calm();
      mine.forEach(function (lane, i) {
        selects[i].value = rhythm.lanes.indexOf(lane);
        lanes[i].name.textContent = lane.name;
      });
      var all = saved(), here = record();
      showLevels(here.levels);
      var others = Object.keys(all).map(function (name) { return all[name]; });
      var learned = others.filter(function (one) { return one.learned; }).length;
      var total = others.reduce(function (sum, one) { return sum + (one.levels || []).length; }, 0);
      progress.textContent = '';
      add(progress, 'span', '', 'Here ' + starsHere() + (here.score ? ' · best ' + here.score : ''));
      add(progress, 'span', '', 'All: ' + learned + ' learned · ' + total + ' ★');
      best.textContent = isStandard() ? '' : 'Free practice: stars count with ' + standard[0].name + ' and ' + standard[1].name + '.';
      forget.hidden = !Object.keys(all).length;
      if (!lesson) keyed(go, '▶ Start', 'Space');
      showPath();
    }

    // The steps of the guide at the top of the window; hidden once the rhythm was played both handed.
    function showPath() {
      var step = lesson ? lesson.guide : record().guided ? GUIDE.length : 0;
      path.hidden = step >= GUIDE.length;
      chips.forEach(function (chip, i) { chip.classList.toggle('sdts-game__step--now', !!lesson && i === step); });
      skip.hidden = !lesson || step >= GUIDE.length - 1;
    }

    function showHelp(isShown) {
      if (isShown && lesson) player.stop();
      dialog.classList.toggle('sdts-game--help', isShown);
      (isShown ? understood : go).focus();
    }

    function isHelp() {
      return dialog.classList.contains('sdts-game--help');
    }

    // The screen after a round or a level: the result, one large button and one small one.
    function invite(text) {
      keyed(go, '▶ ' + text, 'Space');
      aside.textContent = lesson ? 'Stop' : 'Choose level or instruments';
      dialog.classList.add('sdts-game--waiting');
    }

    function calm() {
      dialog.classList.remove('sdts-game--waiting');
    }

    function track(event, data) {
      if (window.sdtsCount) window.sdtsCount(event, Object.assign({ rhythm: rhythm.name }, data));
    }

    function say(hand, text, good) {
      lanes[hand].said.textContent = text;
      lanes[hand].said.dataset.good = good;
    }

    function showScore() {
      points.textContent = lesson.score + ' points';
      combo.textContent = lesson.combo > 1 ? lesson.combo + ' in a row, ×' + factor() : '';
    }

    function factor() {
      return Math.min(4, 1 + Math.floor(lesson.combo / 8));
    }

    function miss(hand, text) {
      lesson.combo = 0;
      say(hand, text, false);
      showScore();
    }

    // Where the time of a stay goes: the start screen, playing, or waiting between two rounds.
    function openVisit() {
      visit = {
        at: performance.now(), phase: 'start', ms: { start: 0, playing: 0, waiting: 0 },
        level: 'none', step: 'none', rounds: 0, caught: 0, missed: 0, extra: 0,
      };
    }

    function phase(name) {
      if (!visit) return;
      var now = performance.now();
      visit.ms[visit.phase] += now - visit.at;
      visit.at = now;
      visit.phase = name;
    }

    // Level, step and the phase at the end tell where the game loses its players.
    function leave(how) {
      if (!visit) return;
      var ms = visit.ms, seconds = function (value) { return Math.round(value / 1000); };
      phase(visit.phase);
      track('groovecatch: left', {
        how: how, at: visit.phase, level: visit.level, step: visit.step,
        open_seconds: seconds(ms.start + ms.playing + ms.waiting), start_seconds: seconds(ms.start),
        playing_seconds: seconds(ms.playing), waiting_seconds: seconds(ms.waiting),
        rounds: visit.rounds, caught: visit.caught, missed: visit.missed, extra: visit.extra,
      });
      visit = null;
    }

    // In a demonstration the drops of both hands fall and catch themselves.
    function newRound(hands, isDemo, beatsInRound) {
      var shown = isDemo ? [0, 1] : hands;
      var barsBefore = rhythm.beatsPerBar < 3 ? 2 : 1, due = [], offsets = [], extra = 0, taps = 0;
      var strokes = Math.ceil(beatsInRound / rhythm.beats) * steps, beats = [];
      var lead = barsBefore * rhythm.beatsPerBar * rhythm.stepsPerBeat;
      return {
        isDemo: isDemo,
        hands: hands,
        lanes: hands.map(function (hand) { return mine[hand]; }),
        tempo: lesson.tempo,
        lead: lead,
        steps: strokes,
        tail: WINDOW,
        // first: the moment of the first step after the count-in.
        begin: function (first, stepSeconds) {
          lanes.forEach(function (lane) { lane.fall.textContent = ''; });
          // The beats of the track, the first of every bar stronger; they show the pulse that a metronome would tick.
          for (var beat = -lead; beat < strokes; beat += rhythm.stepsPerBeat) {
            var isFirst = beat % (rhythm.beatsPerBar * rhythm.stepsPerBeat) === 0;
            lanes.forEach(function (lane) {
              var line = add(lane.fall, 'i', 'sdts-game__beat' + (isFirst ? ' sdts-game__beat--first' : ''));
              line.hidden = true;
              beats.push({ at: first + beat * stepSeconds, line: line });
            });
          }
          for (var step = 0; step < strokes; step++) {
            shown.forEach(function (hand) {
              var lane = mine[hand];
              lane.strokes.forEach(function (stroke) {
                if (stroke.step !== step % steps) return;
                var drop = add(lanes[hand].fall, 'span', 'sdts-game__drop' + (stroke.loud ? ' sdts-game__drop--loud' : ''), stroke.word);
                drop.hidden = true;
                due.push({
                  hand: hand, at: first + step * stepSeconds, reach: Math.min(WINDOW, 0.45 * smallestGap(lane, steps) * stepSeconds),
                  stroke: stroke, seconds: stroke.length * stepSeconds, drop: drop, done: false,
                });
              });
            });
          }
        },
        delay: function (seconds) {
          due.concat(beats).forEach(function (one) { one.at += seconds; });
        },
        tap: function (hand, at) {
          var nearest = due.filter(function (one) { return one.hand === hand; }).reduce(function (found, one) {
            return found && Math.abs(found.at - at) <= Math.abs(one.at - at) ? found : one;
          }, null);
          var stroke = nearest ? nearest.stroke : mine[hand].strokes[0];
          player.sound(mine[hand], stroke, nearest ? nearest.seconds : 0.3);
          taps++;
          if (!nearest || at < due[0].at - due[0].reach) return;   // The count-in: the reader tries the sound.
          var late = at - nearest.at;
          if (nearest.done || Math.abs(late) > nearest.reach) {
            if (at > due[due.length - 1].at) return;   // After the last stroke a hand may tap on; that is no mistake.
            extra++;
            if (visit) visit.extra++;
            miss(hand, 'Extra');
            return;
          }
          var isOnTime = Math.abs(late) <= ON_TIME;
          nearest.done = true;
          nearest.drop.classList.add('sdts-game__drop--caught');
          offsets.push(late);
          if (visit) visit.caught++;
          lesson.combo++;
          lesson.score += (isOnTime ? 100 : 60) * factor();
          say(hand, isOnTime ? 'Perfect!' : late < 0 ? 'Early' : 'Late', true);
          showScore();
        },
        // Draws the drops for what the reader hears now; true ends the drawing.
        frame: function (heard, beatsLeft, isOver) {
          count.textContent = beatsLeft ? String(beatsLeft) : '';
          beats.forEach(function (one) {
            var wait = one.at - heard;
            one.line.hidden = wait > FALL || wait < 0;
            if (!one.line.hidden) one.line.style.top = 100 * (1 - wait / FALL) + '%';
          });
          due.forEach(function (one) {
            var wait = one.at - heard;
            one.drop.hidden = wait > FALL || wait < -0.5;
            if (!one.drop.hidden) one.drop.style.top = 100 * (1 - wait / FALL) + '%';
            if (isDemo && !one.done && wait <= 0) {
              one.done = true;
              one.drop.classList.add('sdts-game__drop--caught');
              say(one.hand, '♪', true);
            }
            if (one.done || -wait <= one.reach) return;
            one.done = true;
            one.drop.classList.add('sdts-game__drop--missed');
            if (visit) visit.missed++;
            miss(one.hand, 'Missed');
          });
          if (isOver) endRound({ isDemo: isDemo, hits: offsets.length, all: due.length, extra: extra, taps: taps, offsets: offsets });
          return isOver;
        },
      };
    }

    // The result in short lines: what matters first and large, what comes next last and marked.
    function show(big, small, next) {
      message.textContent = '';
      if (big) add(message, 'span', 'sdts-game__big', big + ' ');
      small.filter(Boolean).forEach(function (text) { add(message, 'span', 'sdts-game__line', text + ' '); });
      if (next) add(message, 'span', 'sdts-game__next', next);
    }

    function report(played) {
      var mean = played.offsets.reduce(function (sum, one) { return sum + one; }, 0) / (played.offsets.length || 1);
      var text = played.hits + ' of ' + played.all + ' caught';
      if (played.extra) text += ' · ' + played.extra + ' extra';
      if (Math.abs(mean) > ON_TIME / 2) {
        text += ' · ' + Math.round(Math.abs(mean) * 1000) + ' ms ' + (mean < 0 ? 'early' : 'late') + (mean > ON_TIME ? ' (headphones?)' : '');
      }
      return text;
    }

    function task() {
      return (lesson.hands.length === 2 ? 'Both hands' : HANDS[lesson.hands[0]].name + ' hand alone') + ' at ' + lesson.tempo + ' BPM.';
    }

    function instruction() {
      var step = GUIDE[lesson.guide];
      if (!step) return task();
      return step.say + (step.hands.length === 1 ? ' (' + mine[step.hands[0]].name + ')' : '') + ' ' + lesson.tempo + ' BPM.';
    }

    // Both hands at the chosen tempo first. After a miss: slower, one hand, the other hand, both, and up to that tempo again.
    function plan(passed) {
      var both = lesson.hands.length === 2;
      if (!passed) lesson.tempo = Math.max(40, Math.round(lesson.tempo * (both ? 0.8 : 0.9) / 5) * 5);
      else if (both) lesson.tempo = Math.min(lesson.goal, Math.ceil(lesson.tempo * 1.2 / 5) * 5);
      if (both) lesson.hands = passed ? [0, 1] : [0];
      else if (passed) lesson.hands = lesson.hands[0] === 0 ? [1] : [0, 1];
    }

    // Nothing goes on by itself: the reader reads what comes next and confirms it.
    function waitForReader(pause) {
      waiting = pause;
      phase('waiting');
      invite('Continue');
      go.focus();
    }

    function nextStep(pause, big, detail) {
      lesson.guide++;
      lesson.hands = GUIDE[lesson.guide].hands;
      showPath();
      show(big, [detail], 'Next: ' + instruction());
      waitForReader(pause);
    }

    function endRound(played) {
      var share = played.hits / (played.all + played.extra), passed = share >= PASS;
      var pause = player.hold(endLesson);
      round = null;
      if (played.isDemo) {
        dialog.classList.remove('sdts-game--listening');
        nextStep(pause, '', '');
        return;
      }
      if (!played.taps) {
        player.stop();
        message.textContent = 'You did not tap. Press Space when you are ready.';
        invite('Try again');
        return;
      }
      if (visit) visit.rounds++;
      var percent = Math.round(share * 100) + '%';
      var step = GUIDE[lesson.guide], both = lesson.hands.length === 2;
      var learned = passed && both && lesson.tempo >= lesson.goal;
      var counts = isStandard();
      track('groovecatch: round', Object.assign(passed ? { passed_rhythm: rhythm.name } : { failed_rhythm: rhythm.name }, {
        hands: both ? 'both' : HANDS[lesson.hands[0]].name.toLowerCase(), level: lesson.level, step: step ? step.id : 'practice',
        tempo: lesson.tempo, round: done.rounds + 1, hit_percent: Math.round(share * 10) * 10,
        caught: played.hits, missed: played.all - played.hits, extra: played.extra,
        input: lesson.input, offset_ms: Math.round(1000 * played.offsets.reduce(function (sum, one) { return sum + one; }, 0) / (played.offsets.length || 1)),
      }));
      if (step && !both) {   // One hand in the guide: go on whatever the result, nothing is counted.
        nextStep(pause, percent, report(played));
        return;
      }
      done.rounds++;
      if (step) {
        lesson.guide = GUIDE.length;
        write({ guided: true });
      }
      var before = record();
      write({
        score: Math.max(before.score, lesson.score), learned: before.learned || learned && counts,
        levels: learned && counts && !before.levels.includes(lesson.level) ? before.levels.concat(lesson.level) : before.levels,
      });
      if (learned) {
        var seconds = Math.round(done.seconds + (performance.now() - lesson.began) / 1000);
        track('groovecatch: learned', {
          level: lesson.level, tempo: lesson.goal, rounds: done.rounds, seconds: seconds,
          time: seconds < 60 ? 'under 1 min' : seconds < 180 ? '1 to 3 min' : seconds < 600 ? '3 to 10 min' : 'over 10 min',
        });
        var won = ['🏆 ' + (counts ? starsHere() + ' ' : '') + percent, [report(played), 'You have it: ' + rhythm.name + ' at ' + lesson.goal
          + ' BPM, ' + (done.rounds === 1 ? 'in the first round.' : 'after ' + done.rounds + ' rounds.')]];
        var open = levels(), next = open[open.findIndex(function (one) { return one.id === lesson.level; }) + 1];
        if (next) {
          chosen = next.id;
        }
        show(won[0], won[1], next ? 'Next level: ' + next.name + '.' : '');
        player.release();
        endLesson();
        invite(next ? next.name + ' level' : 'Play again');
        done = { rounds: 0, seconds: 0 };
        return;
      }
      plan(passed);
      show(percent, [report(played), passed ? 'Good.' : 'Let us practise.'], 'Next: ' + task());
      waitForReader(pause);
    }

    function playRound() {
      calm();
      player.begin(go, endLesson, function (me) {
        var step = GUIDE[lesson.guide], isDemo = !!step && !step.hands.length;
        phase('playing');
        if (visit) {
          visit.level = lesson.level;
          visit.step = step ? step.id : 'practice';
        }
        lesson.score = lesson.combo = 0;   // Points are for one round, so that practising does not add them up.
        showScore();
        showPath();
        dialog.classList.toggle('sdts-game--listening', isDemo);
        round = newRound(lesson.hands, isDemo, step && step.hands.length < 2 ? GUIDE_BEATS : ROUND_BEATS);
        lanes.forEach(function (lane, hand) {
          say(hand, '', true);
          lane.lane.classList.toggle('sdts-game__lane--rests', !isDemo && !lesson.hands.includes(hand));
        });
        player.start(me, round);
        if (isDemo) keyed(go, '▶ Next', 'Space');
      });
    }

    function endLesson() {
      if (!lesson) return;
      done.seconds += (performance.now() - lesson.began) / 1000;
      round = lesson = waiting = null;
      phase('start');
      dialog.classList.remove('sdts-game--playing', 'sdts-game--listening');
      count.textContent = '';
      keyed(go, '▶ Start', 'Space');
      showSetup();
    }

    function tap(hand, stamp, input) {
      if (!round || !round.hands.includes(hand)) return;
      lesson.input = input;
      // What the reader hears left the page earlier, and the event waited until now.
      var waited = Math.min(Math.max((performance.now() - stamp) / 1000, 0), 0.2);
      round.tap(hand, player.heard() - waited);
      var pad = lanes[hand].pad;
      pad.classList.add('sdts-game__pad--down');
      setTimeout(function () { pad.classList.remove('sdts-game__pad--down'); }, 90);
    }

    // Space starts from anywhere in the window, but still presses the buttons that do something else.
    function isStartKey(event) {
      var own = [close, ask, forget, understood, skip, aside].concat(selects, Array.from(levelBox.children));
      return event.code === 'Space' && !own.includes(event.target);
    }

    // Without a mouse: the arrows pick the level before a lesson, S skips the guide.
    function steer(event) {
      if (event.code === 'KeyS' && !skip.hidden) {
        skip.onclick();
        return true;
      }
      var way = { ArrowLeft: -1, ArrowRight: 1 }[event.code];
      if (!way || lesson || selects.includes(event.target)) return false;
      var open = levels(), next = open[open.findIndex(function (one) { return one.id === level().id; }) + way];
      if (next) {
        chosen = next.id;
        showSetup();
        go.focus();
      }
      return true;
    }

    dialog.onkeydown = function (event) {
      var isPlain = !event.ctrlKey && !event.altKey && !event.metaKey;
      var isOwnSpace = event.code === 'Space' && ![close, ask, forget].includes(event.target);
      if (isPlain && (event.code === 'KeyH' || isHelp() && isOwnSpace)) {
        event.preventDefault();
        ate = event.code === 'Space';
        event.stopPropagation();
        if (event.repeat) return;
        if (isHelp()) understood.onclick();
        else ask.onclick();
        return;
      }
      if (isHelp()) return;   // Nothing else of the game reacts while the help covers it.
      if (!event.ctrlKey && !event.altKey && !event.metaKey && steer(event)) {
        event.preventDefault();
        event.stopPropagation();
        return;
      }
      var hand = HANDS.findIndex(function (one) { return one.code === event.code; });
      if (event.ctrlKey || event.altKey || event.metaKey || (hand < 0 && !isStartKey(event))) return;
      event.preventDefault();
      ate = event.code === 'Space';
      event.stopPropagation();   // The theme listens for keys on the whole window.
      if (event.repeat) return;
      if (hand >= 0) tap(hand, event.timeStamp, 'keys');
      else if (!lesson || waiting || isListening()) go.onclick();   // While tapping, Space does nothing: a slip must not stop the round.
    };
    dialog.onkeyup = function (event) {
      if (event.code !== 'Space' || !ate) return;
      event.preventDefault();
      ate = false;   // A focused button would be pressed again.
    };

    // Enough listening: on to the first step that the reader plays.
    function skipDemo() {
      player.release(player.hold(endLesson));
      round = null;
      lesson.guide++;
      lesson.hands = GUIDE[lesson.guide].hands;
      dialog.classList.remove('sdts-game--listening');
      message.textContent = instruction();
      playRound();
    }

    function isListening() {
      return !!round && round.isDemo;
    }

    aside.onclick = function () {
      if (lesson) player.stop();
      else showSetup();
      go.focus();
    };

    go.onclick = function () {
      if (lesson && isListening()) {
        skipDemo();
        return;
      }
      if (lesson && waiting) {
        var pause = waiting;
        waiting = null;
        if (player.release(pause)) playRound();
        return;
      }
      if (lesson) {
        player.stop();
        return;
      }
      var picked = level();
      var guide = record().guided ? GUIDE.length : 0;
      lesson = {
        level: picked.id, goal: picked.tempo, tempo: picked.tempo, guide: guide, hands: guide ? [0, 1] : GUIDE[0].hands,
        score: 0, combo: 0, began: performance.now(),
      };
      dialog.classList.add('sdts-game--playing');
      showScore();
      showPath();
      message.textContent = instruction();
      playRound();
      track('groovecatch: start', {});
    };

    skip.onclick = function () {
      track('groovecatch: skip guide', {});
      write({ guided: true });
      player.stop();
      go.onclick();
      go.focus();
    };

    forget.onclick = function () {
      save({});
      showSetup();
    };

    opener.onclick = function () {
      player.stop();
      chosen = 'easy';
      showSetup();
      points.textContent = combo.textContent = message.textContent = '';
      dialog.showModal();
      openVisit();
      // The first step of a funnel; returning says only whether this browser holds results.
      track('groovecatch: open', { returning: Object.keys(saved()).length ? 'yes' : 'no' });
      showHelp(!wasHelped());   // focuses a button: the window would focus its close button, and Space would close it
    };
    close.onclick = function () { dialog.close(); };
    ask.onclick = function () {
      if (!isHelp()) track('groovecatch: help', {});
      showHelp(!isHelp());
    };
    understood.onclick = function () {
      setHelped();
      showHelp(false);
    };
    // T opens the game from the page, so that the whole game works without a mouse.
    window.addEventListener('keydown', function (event) {
      var tag = event.target && event.target.tagName;
      if (event.defaultPrevented || event.code !== 'KeyT' || event.ctrlKey || event.altKey || event.metaKey || dialog.open) return;
      if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || event.target && event.target.isContentEditable) return;
      event.preventDefault();
      opener.onclick();
    });
    dialog.onclose = function () {
      leave('closed');   // before the lesson ends, so that the phase is the one the reader left
      if (lesson) player.stop();
    };
    window.addEventListener('visibilitychange', function () {
      if (!document.hidden) {
        if (dialog.open && !visit) openVisit();
        return;
      }
      leave('left the page');
      if (lesson) player.stop();
    });
  };
})();
