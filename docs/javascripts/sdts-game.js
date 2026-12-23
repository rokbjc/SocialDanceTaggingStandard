// "Try it yourself" on the pages of rhythmic feels: the reader catches the strokes of two instruments as they fall.
// sdts-rhythm.js plays the sounds and hands each player of a page to window.sdtsGame.
(function () {
  // One key and one pad for each hand. F would open the search of the theme.
  var HANDS = [{ name: 'Left', code: 'KeyD', key: 'D' }, { name: 'Right', code: 'KeyK', key: 'K' }];
  var ROUND_BEATS = 16, FINGER_GAP = 0.15, WINDOW = 0.12, ON_TIME = 0.045, FALL = 2, PAUSE = 4;   // the last five in seconds
  var STARS = [0.6, 0.8, 0.95], PASS = STARS[1];
  var STORE = 'sdts.game';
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

  function stars(count) {
    return '★'.repeat(count) + '☆'.repeat(STARS.length - count);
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
    // done: rounds and seconds of the lessons on this page since the rhythm was last learned.
    var round = null, lesson = null, done = { rounds: 0, seconds: 0 };
    var chosen = 'normal';

    var dialog = add(player.root, 'dialog', 'sdts-game');
    dialog.setAttribute('aria-label', 'Try it yourself: ' + rhythm.name);
    var head = add(dialog, 'div', 'sdts-game__head');
    add(head, 'strong', '', 'Catch the ' + rhythm.name);
    var close = button(head, 'sdts-game__close', '✕');
    close.setAttribute('aria-label', 'Close the game');

    var setup = add(dialog, 'div', 'sdts-game__setup');
    add(setup, 'p', '', 'Two instruments are yours, the page plays the rest. Catch each drop when it reaches the ring: tap its field, or press '
      + 'D and K; Space starts. Too fast? The game slows down and practises one hand, then the other, then both.');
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
    var forget = button(setup, 'sdts-game__forget', 'Forget my results');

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
        tap(i, event.timeStamp);
      };
      pad.oncontextmenu = function (event) { event.preventDefault(); };   // A long touch would open the menu of the phone.
      return { lane: lane, fall: fall, said: said, pad: pad, name: add(pad, 'span') };
    });
    var go = button(dialog, 'md-button md-button--primary', '▶ Start (Space)');

    // One finger cannot follow every rhythm at the tempo of a song.
    function playable() {
      var gap = Math.min(smallestGap(mine[0], steps), smallestGap(mine[1], steps));
      return Math.max(40, Math.floor(60 * gap / FINGER_GAP / rhythm.stepsPerBeat / 5) * 5);
    }

    // Round to the steps of the tempo slider of the page.
    function byFive(bpm) {
      return Math.max(40, Math.round(bpm / 5) * 5);
    }

    // The levels that two fingers can play with these instruments; a faster rhythm stops at what they can follow.
    function levels() {
      var normal = Math.min(rhythm.bpm, playable());
      return LEVELS.map(function (level) {
        var tempo = level.share === 1 ? normal : Math.min(playable(), byFive(normal * level.share));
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
        add(pick, 'strong', '', one.name + (learned.includes(one.id) ? ' 🏆' : ''));
        add(pick, 'small', '', one.tempo + ' BPM');
        pick.onclick = function () {
          chosen = one.id;
          showSetup();
          go.focus();   // The buttons of the levels are made anew, and Space must still reach the window.
        };
      });
      levelNote.textContent = rhythm.bpm > playable()
        ? 'The song goes at ' + rhythm.bpm + ' BPM, faster than one finger can follow with these two.' : '';
    }

    function showSetup() {
      mine.forEach(function (lane, i) {
        selects[i].value = rhythm.lanes.indexOf(lane);
        lanes[i].name.textContent = lane.name;
      });
      var all = saved(), mineSaved = all[rhythm.name];
      showLevels(mineSaved && mineSaved.levels || []);
      var learned = Object.keys(all).filter(function (name) { return all[name].learned; }).length;
      best.textContent = (mineSaved ? 'Your best here: ' + stars(mineSaved.stars) + ', ' + mineSaved.score + ' points'
        + (mineSaved.learned ? ', learned 🏆' : '') + '. ' : '') + 'Rhythms you have learned: ' + learned + '.';
      forget.hidden = !Object.keys(all).length;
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

    function newRound(hands) {
      var barsBefore = rhythm.beatsPerBar < 3 ? 2 : 1, due = [], offsets = [], extra = 0, taps = 0;
      var strokes = Math.ceil(ROUND_BEATS / rhythm.beats) * steps, beats = [];
      var lead = barsBefore * rhythm.beatsPerBar * rhythm.stepsPerBeat;
      return {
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
            hands.forEach(function (hand) {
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
            extra++;
            miss(hand, 'Extra');
            return;
          }
          var isOnTime = Math.abs(late) <= ON_TIME;
          nearest.done = true;
          nearest.drop.classList.add('sdts-game__drop--caught');
          offsets.push(late);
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
            if (one.done || -wait <= one.reach) return;
            one.done = true;
            one.drop.classList.add('sdts-game__drop--missed');
            miss(one.hand, 'Missed');
          });
          if (isOver) endRound({ hits: offsets.length, all: due.length, extra: extra, taps: taps, offsets: offsets });
          return isOver;
        },
      };
    }

    function report(played) {
      var mean = played.offsets.reduce(function (sum, one) { return sum + one; }, 0) / (played.offsets.length || 1);
      var text = 'You caught ' + played.hits + ' of ' + played.all + (played.extra ? ', with ' + played.extra + ' extra' : '') + '. ';
      if (Math.abs(mean) > ON_TIME / 2) {
        text += 'You are mostly ' + Math.round(Math.abs(mean) * 1000) + ' ms ' + (mean < 0 ? 'early' : 'late')
          + (mean > ON_TIME ? '; wireless headphones can cause that' : '') + '. ';
      }
      return text;
    }

    function task() {
      return (lesson.hands.length === 2 ? 'Both hands' : HANDS[lesson.hands[0]].name + ' hand alone') + ' at ' + lesson.tempo + ' BPM.';
    }

    // Both hands at the chosen tempo first. After a miss: slower, one hand, the other hand, both, and up to that tempo again.
    function plan(passed) {
      var both = lesson.hands.length === 2;
      if (!passed) lesson.tempo = Math.max(40, Math.round(lesson.tempo * (both ? 0.8 : 0.9) / 5) * 5);
      else if (both) lesson.tempo = Math.min(lesson.goal, Math.ceil(lesson.tempo * 1.2 / 5) * 5);
      if (both) lesson.hands = passed ? [0, 1] : [0];
      else if (passed) lesson.hands = lesson.hands[0] === 0 ? [1] : [0, 1];
    }

    function keep(won, learned) {
      var all = saved(), before = all[rhythm.name] || { stars: 0, score: 0, learned: false };
      var passedLevels = before.levels || [];
      if (learned && !passedLevels.includes(lesson.level)) passedLevels = passedLevels.concat(lesson.level);
      all[rhythm.name] = {
        stars: Math.max(before.stars, won), score: Math.max(before.score, lesson.score), learned: before.learned || learned,
        levels: passedLevels,
      };
      save(all);
    }

    function endRound(played) {
      var share = played.hits / (played.all + played.extra), passed = share >= PASS;
      var won = STARS.filter(function (needed) { return share >= needed; }).length;
      var pause = player.hold(endLesson);
      round = null;
      if (!played.taps) {
        player.stop();
        message.textContent = 'You did not tap. Press Start when you are ready.';
        return;
      }
      done.rounds++;
      var both = lesson.hands.length === 2, learned = passed && both && lesson.tempo >= lesson.goal;
      track('rhythm: tap round', {
        hands: both ? 'both' : HANDS[lesson.hands[0]].name.toLowerCase(), level: lesson.level,
        tempo: lesson.tempo, round: done.rounds, hit_percent: Math.round(share * 10) * 10, stars: won,
      });
      // Practising one hand or slowly earns no stars to keep.
      keep(both && lesson.tempo >= lesson.goal ? won : 0, learned);
      if (learned) {
        var seconds = Math.round(done.seconds + (performance.now() - lesson.began) / 1000);
        track('rhythm: learned', {
          level: lesson.level, tempo: lesson.goal, rounds: done.rounds, seconds: seconds,
          time: seconds < 60 ? 'under 1 min' : seconds < 180 ? '1 to 3 min' : seconds < 600 ? '3 to 10 min' : 'over 10 min',
        });
        message.textContent = '🏆 ' + stars(won) + ' ' + report(played) + 'You have it: ' + rhythm.name + ' at ' + lesson.goal + ' BPM, '
          + (done.rounds === 1 ? 'in the first round.' : 'after ' + done.rounds + ' rounds.');
        var open = levels(), next = open[open.findIndex(function (one) { return one.id === lesson.level; }) + 1];
        if (next) {
          chosen = next.id;
          message.textContent += ' Next level: ' + next.name + '.';
        }
        player.release();
        endLesson();
        done = { rounds: 0, seconds: 0 };
        return;
      }
      plan(passed);
      message.textContent = stars(won) + ' ' + report(played) + (passed ? 'Good. ' : 'Let us practise. ') + 'Next: ' + task();
      setTimeout(function () {
        if (player.release(pause)) playRound();
      }, PAUSE * 1000);
    }

    function playRound() {
      player.begin(go, endLesson, function (me) {
        round = newRound(lesson.hands);
        lanes.forEach(function (lane, hand) {
          say(hand, '', true);
          lane.lane.classList.toggle('sdts-game__lane--rests', !lesson.hands.includes(hand));
        });
        player.start(me, round);
      });
    }

    function endLesson() {
      if (!lesson) return;
      done.seconds += (performance.now() - lesson.began) / 1000;
      round = lesson = null;
      dialog.classList.remove('sdts-game--playing');
      count.textContent = '';
      go.textContent = '▶ Start (Space)';
      showSetup();
    }

    function tap(hand, stamp) {
      if (!round || !round.hands.includes(hand)) return;
      // What the reader hears left the page earlier, and the event waited until now.
      var waited = Math.min(Math.max((performance.now() - stamp) / 1000, 0), 0.2);
      round.tap(hand, player.heard() - waited);
      var pad = lanes[hand].pad;
      pad.classList.add('sdts-game__pad--down');
      setTimeout(function () { pad.classList.remove('sdts-game__pad--down'); }, 90);
    }

    // Space starts from anywhere in the window, but still presses the buttons that do something else.
    function isStartKey(event) {
      var own = [close, forget].concat(selects, Array.from(levelBox.children));
      return event.code === 'Space' && !own.includes(event.target);
    }

    dialog.onkeydown = function (event) {
      var hand = HANDS.findIndex(function (one) { return one.code === event.code; });
      if (event.ctrlKey || event.altKey || event.metaKey || (hand < 0 && !isStartKey(event))) return;
      event.preventDefault();
      event.stopPropagation();   // The theme listens for keys on the whole window.
      if (event.repeat) return;
      if (hand >= 0) tap(hand, event.timeStamp);
      else if (!lesson) go.onclick();   // While playing, Space does nothing, so a slip does not stop the round.
    };
    dialog.onkeyup = function (event) {
      if (isStartKey(event)) event.preventDefault();   // A focused button would be pressed again.
    };

    go.onclick = function () {
      if (lesson) {
        player.stop();
        return;
      }
      var picked = level();
      lesson = { level: picked.id, goal: picked.tempo, tempo: picked.tempo, hands: [0, 1], score: 0, combo: 0, began: performance.now() };
      dialog.classList.add('sdts-game--playing');
      showScore();
      message.textContent = task();
      playRound();
      track('rhythm: tap', {});
    };

    forget.onclick = function () {
      save({});
      showSetup();
    };

    opener.onclick = function () {
      player.stop();
      chosen = 'normal';
      showSetup();
      points.textContent = combo.textContent = message.textContent = '';
      dialog.showModal();
      go.focus();   // The window would focus its close button, and Space would close it.
    };
    close.onclick = function () { dialog.close(); };
    dialog.onclose = function () {
      if (lesson) player.stop();
    };
    window.addEventListener('visibilitychange', function () {
      if (lesson && document.hidden) player.stop();
    });
  };
})();
