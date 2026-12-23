// Draws every frame of Kito into src/Kito.App/Sprites. Run from the project folder: node tools/draw-sprites.js
// Pixel characters are listed in src/Kito.App/Sprite.cs. Frame order must match the enums in src/Kito.Core.
const fs = require('fs'), path_ = require('path'), out = path_.join(__dirname, '../src/Kito.App/Sprites'), N = 40;
// Left half of the sitting cat, 16 pixels wide; it is mirrored to make the right half.
const half = `
..OO............
..OWO...........
..OWWOO.........
..OWPPWO........
..OWPPPWOO.OOOOO
..OWPPPPWWOWWWWW
..OWPPPPWWWWWWWW
..OWWPPWWWWWWWWW
..OWWWWWWWWWWWWW
.OWWWWWWWWWWWWWW
.OWWWWWWWWWWWWWW
OWWWWWWWWWWWWWWW
OWWWWWWWWWWWWWWW
OWWWWWWWWWWWWWWW
OWWWWWWWWWWWWWWW
OWWWWWWWWWWWWWWW
OHHHHWWWWWWWWWRR
.OWWWWWWWWWWWWWR
.OWWWWWWWWWWOWWO
..OHHHWWWWWWWOOW
...OOWWWWWWWWWWW
.....OOWWWWWWWWW
.......OOOOOOOOO
.......OWSSSSSSS
......OWWWWWWWWW
......OWWWWWWWWW
.....OWWWWWWWWWW
.....OWWWWWWWWWW
....OWWWWWWWWWWW
....OWWWWWWWWWWW
....OWWWWWWWWWWW
...OWWWWWWWWWWWW
...OWWWWWWWWWWWS
...OWWWWWWWWWWWS
...OWWWWWWWWWWWS
...OWWWWWWOOOOWS
...OWWWWWOWWWWOO
....OWWWWOWWWWWO
.....OOOOOOOOOOO`.trim().split('\n');
const blank = () => Array.from({ length: N }, () => Array(N).fill('.'));
const save = (name, frames) => fs.writeFileSync(`${out}/${name}.txt`, frames.map(g => g.map(r => r.join('')).join('\n')).join('\n\n') + '\n');
const mirror = r => [...r, ...[...r].reverse(), ...'........'];
const shade = g => { for (const r of g) { const e = r.lastIndexOf('O'); if (e > 0 && r[e - 1] === 'W') r[e - 1] = 'S'; } return g; };
const rows = (from, list) => { const g = blank(); list.forEach((r, i) => g[from + i + 1] = mirror(r)); return shade(g); };

// ---- head
const eye = {
  open: ['', '..OOO..', '.OLWEO.', '.OEDEO.', '.OEDEO.', '..OOO..', ''],
  left: ['', '..OOO..', '.OWLEO.', '.ODEEO.', '.ODEEO.', '..OOO..', ''],
  right: ['', '..OOO..', '.OLEWO.', '.OEEDO.', '.OEEDO.', '..OOO..', ''],
  half: ['', '', '', '..OOO..', '.OEDEO.', '..OOO..', ''],
  up: ['', '..OOO..', '.OLWEO.', '.OEDEO.', '.OEEEO.', '..OOO..', ''],
  upLeft: ['', '..OOO..', '.OWLEO.', '.ODEEO.', '.OEEEO.', '..OOO..', ''],
  upRight: ['', '..OOO..', '.OLEWO.', '.OEEDO.', '.OEEEO.', '..OOO..', ''],
  down: ['', '', '..OOO..', '.OLEEO.', '.OEDEO.', '.OEDEO.', '..OOO..'],
  happy: ['', '', '', '..OOO..', '.O...O.', '', ''],
  wide: ['..OOO..', '.OLDEO.', 'OLWDDEO', 'OEDDDEO', 'OEDDDEO', '.OEDEO.', '..OOO..'],
  closed: ['', '', '', '.O...O.', '..OOO..', '', ''] };
function head(kind, twitch) {
  const g = rows(0, half.slice(0, 23));
  for (const x0 of [5, 20]) eye[kind].forEach((r, i) => [...r].forEach((c, j) => { if (c !== '.') g[12 + i][x0 + j] = c; }));
  if (twitch) ['.........', '.........', '.OOO.....', '.OWWOOO..', '..OPPPWOO'].forEach((r, i) => [...r].forEach((c, j) => g[1 + i][j] = c));
  return g;
}
const mouth = (g, list) => { for (const [y, row] of list.entries()) [...row].forEach((c, x) => { if (c !== '.') g[18 + y][12 + x] = c; }); return g; };
const yawn = () => mouth(head('closed'), ['WWOOOOWW', 'WORRRROW', 'WORRRROW', 'WWOOOOWW']);
const meowing = () => mouth(head('up'), ['........', '.OOOOOO.', '.ORRRRO.', '..OOOO..']);
const licking = () => mouth(head('closed'), ['........', '........', '..ORRO..', '...RR...']);
save('Head', [head('open'), head('half'), head('closed'), head('open', true), head('left'), head('right'),
  head('up'), head('upLeft'), head('upRight'), head('down'), head('happy'), head('wide'), yawn(), licking(), meowing()]);

// ---- body: resting, and with the chest full of air
const neck = ['.......OWWWWWWWW', '.......OWWWWWWWW', '.......OWWWWWWWW'];
const body = [...neck, ...half.slice(23)];
const wide = body.map((r, i) => i >= 5 && i <= 14 ? r.slice(1, r.indexOf('O') + 1) + 'W' + r.slice(r.indexOf('O') + 1) : r);

// A front paw lifted for typing: side 0 is the left one, 1 the right one.
function withoutPaw(side) {
  const g = rows(20, body), x = side ? 16 : 9;
  for (let y = 36; y < 39; y++) for (let i = 0; i < 7; i++) g[y][x + i] = 'W';
  return g;
}
function pawUp(side) {
  const g = withoutPaw(side), x = side ? 16 : 9;
  ['.OOOOO.', 'OWWWWWO', 'OWPPPWO', 'OWWWWWO', '.OOOOO.'].forEach((r, y) => [...r].forEach((c, i) => { if (c !== '.') g[31 + y][x + i] = c; }));
  return g;
}

// ---- painting with shapes
function blob(g, inside, fill = 'W', line = 'O') {
  const m = []; for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) if (inside(x, y)) m.push([x, y]);
  const has = new Set(m.map(p => p.join()));
  for (const [x, y] of m) g[y][x] = line && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => !has.has([x + a, y + b].join())) ? line
    : fill === 'W' && (!has.has([x, y + 2].join()) || !has.has([x + 2, y].join())) ? 'S' : fill;
}
const ellipse = (cx, cy, rx, ry) => (x, y) => ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1;
const path = (pts, r) => (x, y) => pts.some(([px, py], i) => { if (!i) return false; const [ax, ay] = pts[i - 1], dx = px - ax, dy = py - ay;
  const t = Math.max(0, Math.min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy || 1))); return Math.hypot(x - ax - t * dx, y - ay - t * dy) <= r; });
const bezier = (a, b, c, d) => Array.from({ length: 13 }, (_, i) => { const t = i / 12, u = 1 - t; return [0, 1].map(k => u ** 3 * a[k] + 3 * u * u * t * b[k] + 3 * u * t * t * c[k] + t ** 3 * d[k]); });

// ---- tail: seven positions from curled in to swung out
save('Tail', Array.from({ length: 7 }, (_, i) => { const s = (i - 3) / 3, g = blank();
  blob(g, path(bezier([24, 36.5], [34 + s, 38], [36.5 + s * .5, 32], [33.2 + s * 3, 26.5 + Math.abs(s) * 1.2 + (s > 0 ? s * 1.5 : 0)]), 2.6)); return g; }));

// ---- roll: Kito lies along the x axis and turns around it. angle 0 = belly to the viewer, 90 = belly up, 180 = back to the viewer
const rad = d => d * Math.PI / 180;
function roll(phi, n) {
  const g = blank(), by = 29.5;
  blob(g, ellipse(19.5, 37, 19.6, 2.9), 'N', null);
  for (let i = 0; i < 14; i++) { const x = (i * 11 + 3) % 38 + 1, y = 36 + i % 4; if (g[y][x] === 'N') g[y][x] = 'M'; }
  const up = Math.sin(rad(phi));
  blob(g, path(bezier([32, 33], [36, 35], [37, 32], [36.6, 31 - 6 * up]), 2.1));
  const legs = [[20.5, -26, -1], [30, -26, 1.5], [22.5, 26, 0], [32, 26, 1.5]].map(([x, d, lean]) => ({ x, lean, a: rad(phi + d) }));
  const leg = l => { const s = Math.sin(l.a), tip = [l.x + l.lean * Math.abs(s), by - s * 11]; blob(g, path([[l.x, by - s * 4.5], tip], 2.4));
    if (Math.cos(l.a) > .5) for (const k of [0, 1]) g[Math.round(tip[1])][Math.round(tip[0]) + k - 1] = 'P'; };
  legs.filter(l => Math.cos(l.a) < 0).forEach(leg);
  blob(g, ellipse(24.5, by, 11, 7.2));
  legs.filter(l => Math.cos(l.a) >= 0).forEach(leg);
  const tilt = rad(-26 + phi / 180 * 52), hx = 10.5 + up, hy = 28.5, c = Math.cos(tilt), s = Math.sin(tilt);
  const at = (u, v) => [Math.round(hx + u * c - v * s), Math.round(hy + u * s + v * c)];
  const local = (x, y) => [(x - hx) * c + (y - hy) * s, -(x - hx) * s + (y - hy) * c];
  const ear = (side, k, base) => (x, y) => { const [u, v] = local(x, y), h = (-v - base) / (11 - base - k); return h >= 0 && h <= 1 && u * side >= 1.8 + k + 3.2 * h && u * side <= 9 - k - 1.6 * h; };
  for (const e of [-1, 1]) { blob(g, ear(e, 0, 2)); blob(g, ear(e, 1.3, 4.5), 'P', null); }
  blob(g, (x, y) => { const [u, v] = local(x, y); return (u / 9.2) ** 2 + (v / 7.4) ** 2 <= 1; });
  const px = (u, v, list) => { const [x, y] = at(u, v); for (const [i, j, col] of list) g[y + j][x + i] = col; };
  for (const e of [-1, 1]) { px(e * 4.3, -.5, [[-1, 0, 'O'], [0, -1, 'O'], [1, 0, 'O']]); }
  px(0, 1.6, [[0, 0, 'R'], [-1, 0, 'R'], [-2, 1, 'O'], [-1, 2, 'O'], [0, 1, 'O'], [1, 2, 'O'], [2, 1, 'O']]);
  for (const [x, y] of [[[2, 36], [36, 35]], [[1, 35], [38, 33]], [[3, 36], [35, 36]]][n % 3]) if (g[y][x] === '.') g[y][x] = 'M';
  return g;
}
save('Roll', Array.from({ length: 9 }, (_, i) => roll(8 + i * 19.5, i)));

// ---- body while she is held up: legs and tail hang down and swing
function hang(sway) {
  const g = blank(), foot = x => [x + sway * 2, 37];
  blob(g, path(bezier([16, 32], [19 + sway, 35], [22 + sway * 3, 34], [25 + sway * 4, 38]), 1.7));
  blob(g, path([[8.5, 24], [6 + sway, 31]], 2.3)); blob(g, path([[22.5, 24], [25 + sway, 31]], 2.3));
  blob(g, path([[12, 30], foot(11)], 2.5)); blob(g, path([[19, 30], foot(20)], 2.5));
  blob(g, (x, y) => y > 18 && path([[15.5, 20], [15.5 + sway * .7, 30]], 7)(x, y));
  return g;
}
save('Body', [rows(20, body), rows(20, wide), pawUp(0), pawUp(1), hang(-1), hang(0), hang(1), withoutPaw(0)]);

// ---- the paw she washes with, drawn over the head: rising, at the mouth (two heights), over the cheek, the eye and the ear
save('Paw', [[11, 28], [13, 25], [14, 23], [10, 20], [8, 15.5], [7, 11.5]].map(([x, y]) => { const g = blank();
  const arm = path([[9.5, 33], [(9.5 + x) / 2 - 1.5, (33 + y) / 2], [x, y]], 2.6), toes = ellipse(x, y, 3.4, 3.1);
  blob(g, (a, b) => arm(a, b) || toes(a, b));
  // Open the shoulder end, so the arm grows out of the body.
  for (let yy = 34; yy < 37; yy++) for (let xx = 6; xx < 14; xx++) g[yy][xx] = '.';
  return g; }))

// ---- hearts that rise next to her head while she is happy
const heart = ['.O.O.', 'OPOPO', 'OPPPO', '.OPO.', '..O..'];
save('Hearts', Array.from({ length: 8 }, (_, i) => { const g = blank();
  for (const [k, x] of [[0, 34], [4, 33]]) { const step = (i + k) % 8, y = 21 - step * 3; heart.forEach((r, j) => [...r].forEach((c, n) => { const yy = y + j, xx = x + n + (step % 4 > 1 ? 1 : 0); if (c !== '.' && yy >= 0 && xx < N) g[yy][xx] = c; })); }
  return g; }));

// ---- a small head for the side views, turned slightly to the right
function smallHead(g, hx, hy, tiltDegrees, eyes) {
  const tilt = rad(tiltDegrees), c = Math.cos(tilt), s = Math.sin(tilt);
  const local = (x, y) => [(x - hx) * c + (y - hy) * s, -(x - hx) * s + (y - hy) * c];
  const ear = (side, k, base) => (x, y) => { const [u, v] = local(x, y), h = (-v - base) / (11 - base - k); return h >= 0 && h <= 1 && u * side >= 1.8 + k + 3.2 * h && u * side <= 9 - k - 1.6 * h; };
  for (const e of [-1, 1]) { blob(g, ear(e, 0, 2)); blob(g, ear(e, 1.3, 4.5), 'P', null); }
  blob(g, (x, y) => { const [u, v] = local(x, y); return (u / 8.6) ** 2 + (v / 7.2) ** 2 <= 1; });
  const px = (u, v, list) => { const x = Math.round(hx + u * c - v * s), y = Math.round(hy + u * s + v * c); for (const [i, j, col] of list) if (g[y + j]?.[x + i] !== undefined) g[y + j][x + i] = col; };
  const shape = { open: [[-1, -1, 'L'], [0, -1, 'D'], [1, -1, 'E'], [-1, 0, 'E'], [0, 0, 'D'], [1, 0, 'E'], [-1, 1, 'E'], [0, 1, 'D'], [1, 1, 'E']],
    happy: [[-1, 0, 'O'], [0, -1, 'O'], [1, 0, 'O']], closed: [[-1, 0, 'O'], [0, 1, 'O'], [1, 0, 'O']] }[eyes];
  for (const e of [-1, 1]) px(1.6 + e * 3.8, -1, shape);
  px(1.8, 2, [[0, 0, 'R'], [1, 0, 'R'], [-1, 1, 'O'], [0, 2, 'O'], [1, 1, 'O'], [2, 2, 'O'], [3, 1, 'O']]);
}

// ---- side views. rear and front are the ends of the body; feet are [x, y] for far hind, far front, near hind, near front
function side({ rear, front, feet, head: [hx, hy, tilt = 0], eyes = 'open', tail, thickness = 6 }) {
  const g = blank(), hips = [[rear[0] + 2, rear[1] + 3], [front[0] + 1, front[1] + 3], [rear[0] - 1, rear[1] + 3], [front[0] - 2, front[1] + 3]];
  const leg = (i, fill) => { const [ax, ay] = hips[i], [bx, by] = feet[i], hind = i % 2 === 0; blob(g, path([[ax, ay], [(ax + bx) / 2 + (hind ? -1 : .7), (ay + by) / 2], [bx, by]], 2.1), fill); };
  blob(g, path(bezier([rear[0] - 3, rear[1]], ...tail), 1.9));
  leg(0, 'S'); leg(1, 'S');
  blob(g, path([rear, front], thickness));
  leg(2, 'W'); leg(3, 'W');
  // Remove the outline between the near legs and the body, so they read as one shape.
  for (const i of [2, 3]) { const [ax, ay] = hips[i]; for (let y = ay - 3; y <= ay + 1; y++) for (let x = ax - 2; x <= ax + 2; x++) { const X = Math.round(x), Y = Math.round(y); if (g[Y]?.[X] === 'O' && path([rear, front], thickness - 1)(X, Y)) g[Y][X] = 'W'; } }
  smallHead(g, hx, hy, tilt, eyes);
  return g;
}
// Walking: the foot on the ground moves back 2 pixels per frame, exactly as fast as the window moves forward.
save('Walk', Array.from({ length: 8 }, (_, i) => {
  const foot = (base, offset) => { const p = (i + offset) % 8; return p < 4 ? [base + 3 - p * 2, 37] : [base - 5 + (p - 3) * 2, 37 - [2, 3, 2, 1][p - 4]]; };
  const bob = i % 4 < 2 ? 0 : 1, wave = Math.sin(2 * Math.PI * i / 8);
  return side({ rear: [10, 26 + bob], front: [21, 26 + bob], head: [29.5, 19 + bob], tail: [[2, 24], [6, 16], [3 + wave * 1.6, 11 + bob]],
    feet: [foot(11, 0), foot(24, 6), foot(8, 4), foot(21, 2)] });
}));
save('Run', Array.from({ length: 6 }, (_, i) => {
  const a = 2 * Math.PI * i / 6, reach = Math.cos(a), hop = Math.round(1.5 + 1.5 * Math.cos(a)), lift = Math.max(0, Math.sin(a)) * 3;
  const y = 27 - hop, down = 37 - hop * .7;
  return side({ rear: [9.5 - reach, y], front: [21.5 + reach, y - reach], head: [30, 20 - hop + (reach < 0 ? 1 : 0)], tail: [[2, y + 1], [3, y - 4], [2.5, y - 8 - reach]], thickness: 5.8 - reach * .4,
    feet: [[10 - reach * 5, down - lift], [24 + reach * 6, down], [7 - reach * 5, down - lift], [21 + reach * 6, down]] });
}));
// Crouching before a chase: chest low, rear wiggling.
save('Crouch', [-1, 1].map(w => side({ rear: [10, 29 + w * .6], front: [21, 32], head: [29.5, 27], tail: [[3, 28], [3, 24], [4 + w * 2, 20]], feet: [[12, 37], [27, 37], [8, 37], [24, 37]], thickness: 5.6 })));
// Stretching: from standing to front paws far forward and rear up.
save('Stretch', [0, .5, 1].map(k => side({ rear: [10, 26 - k], front: [21 - k, 26 + k * 5.5], head: [29.5 - k * 2, 19 + k * 8, k * 6], eyes: k ? 'happy' : 'open', tail: [[3, 23], [5, 16], [3 + k * 3, 11 - k * 2]],
  feet: [[11, 37], [24 + k * 11, 37], [8, 37], [21 + k * 11, 37]] })));

// ---- sleeping: curled up and breathing slowly, with a rising Z
save('Sleep', Array.from({ length: 8 }, (_, i) => {
  const g = blank(), air = (1 - Math.cos(2 * Math.PI * i / 8)) / 2;
  blob(g, ellipse(22, 31 - air * .5, 14.5, 7.4 + air));
  smallHead(g, 11, 30.5, -8, 'closed');
  blob(g, path(bezier([34, 32], [37, 38], [26, 37], [17, 36.4]), 2.2));
  const z = (x, y, size) => { for (let k = 0; k < size; k++) for (const [a, b] of [[k, 0], [size - 1 - k, k], [k, size - 1]]) if (g[y + b]?.[x + a] === '.') g[y + b][x + a] = 'O'; };
  z(21 + (i >> 2), 18 - (i >> 1), 3); z(26 + (i >> 2), 11 - (i >> 1), 4); if (i > 3) z(32, 4 - (i - 4 >> 1), 5);
  return g;
}));

// ---- things in front of her: the bowl (empty, full, half full, nearly empty) and the ball of yarn rolling from left to right
const bowl = food => { const g = blank(), x0 = 9;
  const shape = ['.OOOOOOOOOOOO.', 'OAAAAAAAAAAAAO', 'OAAAAAAAAAAAAO', '.OAAAAAAAAAAO.', '..OOOOOOOOOO..'];
  shape.forEach((row, y) => [...row].forEach((c, x) => { if (c !== '.') g[35 + y][x0 + x] = c; }));
  const heap = [[], ['....OOOOOO....', '..OOMMNMMMOO..', '.OMMNMMMNMMMO.'], ['...OOOOOOOO...', '.OOMMNMMNMMOO.'], ['..OOMMNMMMOO..']][food];
  heap.forEach((row, y) => [...row].forEach((c, x) => { if (c !== '.') g[36 - heap.length + y][x0 + x] = c; }));
  return g; };
const yarn = i => { const g = blank(), x = 6 + i * 3, turn = i * 50;
  blob(g, ellipse(x, 35.3, 4.4, 4.2), 'A');
  for (const d of [0, 60, 120]) for (const k of [-2, -1, 0, 1, 2]) { const a = rad(turn + d), xx = Math.round(x + Math.cos(a) * k + Math.sin(a) * 1.2), yy = Math.round(35.3 + Math.sin(a) * k - Math.cos(a) * 1.2); if (g[yy]?.[xx] === 'A' && d === 0) g[yy][xx] = 'P'; }
  for (let k = 5; k < 5 + i; k++) { const xx = x - k; if (xx >= 0) g[39 - (k % 5 === 0 ? 1 : 0)][xx] = 'A'; }
  return g; };
save('Props', [bowl(0), bowl(1), bowl(2), bowl(3), ...Array.from({ length: 9 }, (_, i) => yarn(i))]);
