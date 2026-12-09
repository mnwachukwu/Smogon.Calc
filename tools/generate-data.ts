import {createRequire} from 'node:module';
import {closeSync, existsSync, fsyncSync, mkdirSync, openSync, readFileSync, renameSync, rmSync, writeSync} from 'node:fs';
import {join} from 'node:path';

import calc from '@smogon/calc';

const EXPECTED_VERSION = '0.12.0';
const EXPECTED_GIT_HEAD = 'd7a69cf40616057ef40faf7623df7a628e58b535';
const GEN_COUNT = 10;
const CHUNK_SIZE = 250;
const OUT_DIR = join(import.meta.dirname, '..', 'src', 'Smogon.Calc', 'Data');
const INTEGER_KEY = /^\d+$/;

const lib: any = calc;

type Kind =
  | 'string' | 'number' | 'boolean' | 'pair' | 'strings' | 'types'
  | 'multihit' | 'self' | 'boosts' | 'bs' | 'abilities';
type Member = readonly [name: string, kind: Kind];

const MOVE_MEMBERS: readonly Member[] = [
  ['name', 'string'],
  ['type', 'string'],
  ['category', 'string'],
  ['secondaries', 'boolean'],
  ['target', 'string'],
  ['recoil', 'pair'],
  ['hasCrashDamage', 'boolean'],
  ['mindBlownRecoil', 'boolean'],
  ['struggleRecoil', 'boolean'],
  ['willCrit', 'boolean'],
  ['drain', 'pair'],
  ['priority', 'number'],
  ['self', 'self'],
  ['ignoreDefensive', 'boolean'],
  ['overrideOffensiveStat', 'string'],
  ['overrideDefensiveStat', 'string'],
  ['overrideOffensivePokemon', 'string'],
  ['overrideDefensivePokemon', 'string'],
  ['breaksProtect', 'boolean'],
  ['isZ', 'boolean'],
  ['isMax', 'boolean'],
  ['multihit', 'multihit'],
  ['multiaccuracy', 'boolean'],
  ['bp', 'number'],
  ['zp', 'number'],
  ['maxPower', 'number'],
  ['makesContact', 'boolean'],
  ['isPunch', 'boolean'],
  ['isBite', 'boolean'],
  ['isBullet', 'boolean'],
  ['isSound', 'boolean'],
  ['isPulse', 'boolean'],
  ['isSlicing', 'boolean'],
  ['isWind', 'boolean'],
];
const MOVE_REQUIRED: string[] = [];

const SPECIES_MEMBERS: readonly Member[] = [
  ['types', 'types'],
  ['bs', 'bs'],
  ['weightkg', 'number'],
  ['gender', 'string'],
  ['nfe', 'boolean'],
  ['abilities', 'abilities'],
  ['canGigantamax', 'string'],
  ['otherFormes', 'strings'],
  ['baseSpecies', 'string'],
];
const SPECIES_REQUIRED = ['types', 'bs', 'weightkg'];

const BS_MEMBERS: readonly Member[] = [
  ['hp', 'number'],
  ['at', 'number'],
  ['df', 'number'],
  ['sa', 'number'],
  ['sd', 'number'],
  ['sl', 'number'],
  ['sp', 'number'],
];
const BS_REQUIRED = ['hp', 'at', 'df', 'sp'];

const STAT_MEMBERS: readonly Member[] = [
  ['hp', 'number'],
  ['atk', 'number'],
  ['def', 'number'],
  ['spa', 'number'],
  ['spd', 'number'],
  ['spe', 'number'],
  ['spc', 'number'],
];

const SELF_MEMBERS: readonly Member[] = [['boosts', 'boosts']];

function fail(message: string): never {
  throw new Error(message);
}

function describe(value: unknown): string {
  if (value === null) return 'null';
  if (Array.isArray(value)) return 'array';
  return typeof value;
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function keysOf(value: unknown, where: string): string[] {
  if (!isObject(value)) fail(`${where}: expected an object, got ${describe(value)}`);
  const keys = Object.keys(value);
  for (const key of keys) {
    if (INTEGER_KEY.test(key)) fail(`${where}: key "${key}" is integer-like, so JS would iterate it first`);
  }
  return keys;
}

function csString(value: unknown, where: string): string {
  if (typeof value !== 'string') fail(`${where}: expected a string, got ${describe(value)}`);
  let out = '"';
  for (let i = 0; i < value.length; i++) {
    const c = value.charCodeAt(i);
    if (c === 0x22) out += '\\"';
    else if (c === 0x5c) out += '\\\\';
    else if (c < 0x20 || c > 0x7e) out += `\\u${c.toString(16).toUpperCase().padStart(4, '0')}`;
    else out += value[i];
  }
  return `${out}"`;
}

function csNumber(value: unknown, where: string): string {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    fail(`${where}: expected a finite number, got ${typeof value === 'number' ? String(value) : describe(value)}`);
  }
  if (Object.is(value, -0)) fail(`${where}: negative zero`);
  return String(value);
}

function csBoolean(value: unknown, where: string): string {
  if (typeof value !== 'boolean') fail(`${where}: expected a boolean, got ${describe(value)}`);
  return value ? 'true' : 'false';
}

function csStringList(value: unknown, where: string, min: number, max: number): string {
  if (!Array.isArray(value) || value.length < min || value.length > max) {
    fail(`${where}: expected an array of ${min}-${max} strings`);
  }
  return `[${value.map((s, i) => csString(s, `${where}[${i}]`)).join(', ')}]`;
}

function csNumberList(value: unknown, where: string, length: number): string[] {
  if (!Array.isArray(value) || value.length !== length) fail(`${where}: expected an array of ${length} numbers`);
  return value.map((n, i) => csNumber(n, `${where}[${i}]`));
}

function emitValue(kind: Kind, value: unknown, where: string): string {
  switch (kind) {
    case 'string':
      return csString(value, where);
    case 'number':
      return csNumber(value, where);
    case 'boolean':
      return csBoolean(value, where);
    case 'pair':
      return `[${csNumberList(value, where, 2).join(', ')}]`;
    case 'strings':
      return csStringList(value, where, 0, Infinity);
    case 'types':
      return csStringList(value, where, 1, 2);
    case 'multihit':
      if (typeof value === 'number') return `${csNumber(value, where)}d`;
      if (!Array.isArray(value) || value.length === 0) fail(`${where}: expected a number or a non-empty array of numbers`);
      return `new double[] { ${value.map((n, i) => csNumber(n, `${where}[${i}]`)).join(', ')} }`;
    case 'self':
      return initializer('I.SelfOrSecondaryEffect', value, SELF_MEMBERS, [], where);
    case 'boosts':
      return initializer('I.PartialStatsTable', value, STAT_MEMBERS, [], where);
    case 'bs':
      return initializer('SpeciesDataBs', value, BS_MEMBERS, BS_REQUIRED, where);
    case 'abilities': {
      if (!isObject(value)) fail(`${where}: expected an object, got ${describe(value)}`);
      const keys = Object.keys(value);
      if (keys.length !== 1 || keys[0] !== '0') fail(`${where}: expected exactly the key "0", got ${JSON.stringify(keys)}`);
      return `[${csString(value['0'], `${where}.0`)}]`;
    }
  }
}

function initializer(
  typeName: string, value: unknown, members: readonly Member[], required: readonly string[], where: string
): string {
  const keys = keysOf(value, where);
  const obj = value as Record<string, unknown>;
  for (const key of keys) {
    if (!members.some(([name]) => name === key)) fail(`${where}: unknown member "${key}"`);
  }
  for (const name of required) {
    if (obj[name] === undefined || obj[name] === null) fail(`${where}: missing required member "${name}"`);
  }
  const parts: string[] = [];
  for (const [name, kind] of members) {
    const member = obj[name];
    if (member === undefined || member === null) continue;
    parts.push(`${name} = ${emitValue(kind, member, `${where}.${name}`)}`);
  }
  return parts.length === 0 ? `new ${typeName}()` : `new ${typeName} { ${parts.join(', ')} }`;
}

function genTables(table: string, value: unknown): unknown[] {
  if (!Array.isArray(value) || value.length !== GEN_COUNT) {
    fail(`${table}: expected ${GEN_COUNT} entries in the order CHAMPIONS, RBY, GSC, ADV, DPP, BW, XY, SM, SS, SV`);
  }
  return value;
}

function emitChunked(method: string, dictType: string, entries: readonly (readonly [string, string])[]): string[] {
  const chunks: (readonly [string, string])[][] = [];
  for (let i = 0; i < entries.length; i += CHUNK_SIZE) chunks.push(entries.slice(i, i + CHUNK_SIZE));

  const lines: string[] = [];
  lines.push(`    private static ${dictType} ${method}()`, '    {', `        var m = new ${dictType}();`);
  for (let c = 0; c < chunks.length; c++) lines.push(`        ${method}_${c}(m);`);
  lines.push('        return m;', '    }');
  for (let c = 0; c < chunks.length; c++) {
    lines.push('', `    private static void ${method}_${c}(${dictType} m)`, '    {');
    for (const [key, expr] of chunks[c]) lines.push(`        m.Add(${key}, ${expr});`);
    lines.push('    }');
  }
  return lines;
}

function emitPerGenDictionaries(
  table: string, valueType: string, value: unknown, entryExpr: (entry: unknown, where: string) => string
): string[] {
  const tables = genTables(table, value);
  const dictType = `OrderedDictionary<string, ${valueType}>`;
  const firstIndex = new Map<unknown, number>();
  const head: string[] = [];
  const bodies: string[][] = [];

  head.push(`    private static ${dictType}[] build${table}()`, '    {', `        var t = new ${dictType}[${GEN_COUNT}];`);
  for (let i = 0; i < GEN_COUNT; i++) {
    const earlier = firstIndex.get(tables[i]);
    if (earlier !== undefined) {
      head.push(`        t[${i}] = t[${earlier}];`);
      continue;
    }
    firstIndex.set(tables[i], i);
    head.push(`        t[${i}] = build${table}${i}();`);
    const where = `${table}[${i}]`;
    const entries = keysOf(tables[i], where).map(
      (key): [string, string] => [csString(key, `${where} key`), entryExpr((tables[i] as any)[key], `${where}[${JSON.stringify(key)}]`)]
    );
    bodies.push(emitChunked(`build${table}${i}`, dictType, entries));
  }
  head.push('        return t;', '    }');

  const lines = head;
  for (const body of bodies) lines.push('', ...body);
  return lines;
}

function emitStringArrays(table: string, value: unknown): string[] {
  const tables = genTables(table, value);
  const firstIndex = new Map<unknown, number>();
  const lines: string[] = [];
  lines.push(`    private static string[][] build${table}()`, '    {', `        var t = new string[${GEN_COUNT}][];`);
  for (let i = 0; i < GEN_COUNT; i++) {
    const earlier = firstIndex.get(tables[i]);
    if (earlier !== undefined) {
      lines.push(`        t[${i}] = t[${earlier}];`);
      continue;
    }
    firstIndex.set(tables[i], i);
    const list = tables[i];
    const where = `${table}[${i}]`;
    if (!Array.isArray(list)) fail(`${where}: expected an array, got ${describe(list)}`);
    if (list.length === 0) {
      lines.push(`        t[${i}] = [];`);
      continue;
    }
    lines.push(`        t[${i}] =`, '        [');
    for (let j = 0; j < list.length; j++) lines.push(`            ${csString(list[j], `${where}[${j}]`)},`);
    lines.push('        ];');
  }
  lines.push('        return t;', '    }');
  return lines;
}

function emitMegaStones(value: unknown): string[] {
  const entries = keysOf(value, 'MEGA_STONES').map((key): [string, string] => {
    const where = `MEGA_STONES[${JSON.stringify(key)}]`;
    const row = (value as any)[key];
    const pairs = keysOf(row, where).map(
      (species) => `{ ${csString(species, `${where} key`)}, ${csString(row[species], `${where}[${JSON.stringify(species)}]`)} }`
    );
    return [csString(key, 'MEGA_STONES key'), `new OrderedDictionary<string, string> { ${pairs.join(', ')} }`];
  });
  return emitChunked('buildMEGA_STONES', 'OrderedDictionary<string, OrderedDictionary<string, string>>', entries);
}

function emitBerries(): string[] {
  const berries = new Map<string, {t: string; p: number}>();
  for (let g = 0; g < GEN_COUNT; g++) {
    for (const item of lib.Generations.get(g).items) {
      const naturalGift = item.naturalGift;
      if (!naturalGift) continue;
      const where = `Generations.get(${g}).items "${item.name}"`;
      csString(item.name, where);
      const t: string = naturalGift.type;
      csString(t, `${where}.naturalGift.type`);
      csNumber(naturalGift.basePower, `${where}.naturalGift.basePower`);
      const p: number = naturalGift.basePower + (g < 6 ? 20 : 0);
      const previous = berries.get(item.name);
      if (previous !== undefined && (previous.t !== t || previous.p !== p)) {
        fail(`${where}: generations disagree on the berry (${previous.t}/${previous.p} against ${t}/${p})`);
      }
      berries.set(item.name, {t, p});
    }
  }
  const entries = [...berries].map(
    ([name, {t, p}]): [string, string] => [csString(name, 'BERRIES key'), `(${csString(t, 'BERRIES type')}, ${csNumber(p, 'BERRIES power')})`]
  );
  return emitChunked('buildBERRIES', 'OrderedDictionary<string, (string t, double p)>', entries);
}

function emitNatures(value: unknown): string[] {
  const entries = keysOf(value, 'NATURES').map((key): [string, string] => [
    csString(key, 'NATURES key'),
    csStringList((value as any)[key], `NATURES[${JSON.stringify(key)}]`, 2, 2),
  ]);
  return emitChunked('buildNATURES', 'OrderedDictionary<string, string[]>', entries);
}

function emitTypeRow(row: unknown, where: string): string {
  const pairs = keysOf(row, where).map(
    (type) => `{ ${csString(type, `${where} key`)}, ${csNumber((row as any)[type], `${where}[${JSON.stringify(type)}]`)} }`
  );
  return `new OrderedDictionary<string, double> { ${pairs.join(', ')} }`;
}

function fileText(usesAlias: boolean, className: string, blocks: string[][]): string {
  const lines = ['// <auto-generated/>', '#nullable enable', ''];
  if (usesAlias) lines.push('using I = Smogon.Calc.Data.Interface;', '');
  lines.push('namespace Smogon.Calc.Data;', '', `public partial class ${className}`, '{');
  blocks.forEach((block, i) => {
    if (i > 0) lines.push('');
    lines.push(...block);
  });
  lines.push('}');
  return `${lines.join('\n')}\n`;
}

function checkPackage(): void {
  const require = createRequire(import.meta.url);
  const pkg = JSON.parse(readFileSync(require.resolve('@smogon/calc/package.json'), 'utf8'));
  if (pkg.version !== EXPECTED_VERSION) fail(`@smogon/calc is ${pkg.version}, expected exactly ${EXPECTED_VERSION}`);
  if (pkg.gitHead === undefined) {
    console.log('notice: the installed package.json carries no gitHead; commit not checked');
  } else if (pkg.gitHead !== EXPECTED_GIT_HEAD) {
    fail(`@smogon/calc gitHead is ${pkg.gitHead}, expected ${EXPECTED_GIT_HEAD}`);
  }
}

function writeAtomically(target: string, text: string): void {
  if (!/^[\x00-\x7f]*$/.test(text) || text.includes('\r')) fail(`${target}: output is not ASCII with LF endings`);
  const bytes = Buffer.from(text, 'utf8');
  if (existsSync(target) && readFileSync(target).equals(bytes)) {
    console.log(`unchanged ${target}`);
    return;
  }
  const temp = `${target}.tmp`;
  try {
    const fd = openSync(temp, 'w');
    try {
      writeSync(fd, bytes);
      fsyncSync(fd);
    } finally {
      closeSync(fd);
    }
    renameSync(temp, target);
  } catch (error) {
    rmSync(temp, {force: true});
    throw error;
  }
  console.log(`wrote ${target}`);
}

function main(): void {
  checkPackage();

  const outputs = new Map<string, string>();
  outputs.set('Abilities.g.cs', fileText(false, 'Abilities', [emitStringArrays('ABILITIES', lib.ABILITIES)]));
  outputs.set('Items.g.cs', fileText(false, 'Items', [
    emitStringArrays('ITEMS', lib.ITEMS),
    emitMegaStones(lib.MEGA_STONES),
    emitBerries(),
  ]));
  outputs.set('Moves.g.cs', fileText(true, 'Moves', [
    emitPerGenDictionaries('MOVES', 'MoveData', lib.MOVES,
      (entry, where) => initializer('MoveData', entry, MOVE_MEMBERS, MOVE_REQUIRED, where)),
  ]));
  outputs.set('Natures.g.cs', fileText(false, 'Natures', [emitNatures(lib.NATURES)]));
  outputs.set('Species.g.cs', fileText(false, 'Species', [
    emitPerGenDictionaries('SPECIES', 'SpeciesData', lib.SPECIES,
      (entry, where) => initializer('SpeciesData', entry, SPECIES_MEMBERS, SPECIES_REQUIRED, where)),
  ]));
  outputs.set('Types.g.cs', fileText(false, 'Types', [
    emitPerGenDictionaries('TYPE_CHART', 'OrderedDictionary<string, double>', lib.TYPE_CHART, emitTypeRow),
  ]));

  mkdirSync(OUT_DIR, {recursive: true});
  for (const [name, text] of outputs) writeAtomically(join(OUT_DIR, name), text);
}

try {
  main();
} catch (error) {
  console.error(error instanceof Error ? error.message : error);
  process.exitCode = 1;
}
