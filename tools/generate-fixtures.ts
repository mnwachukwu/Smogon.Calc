import {closeSync, existsSync, fsyncSync, mkdirSync, openSync, readFileSync, renameSync, rmSync, writeSync} from 'node:fs';
import {dirname, join} from 'node:path';

import {Dex} from '@pkmn/dex';
import {Generations} from './gen.ts';

const EXPECTED_DEX_VERSION = '0.10.5';
const GENS = [1, 2, 3, 4, 5, 6, 7, 8, 9];
const KINDS = ['items', 'moves', 'types', 'natures'] as const;
const SPECIES_GEN = 5;
const TARGET = join(import.meta.dirname, '..', 'tests', 'Smogon.Calc.Tests', 'Fixtures', 'pkmn.json');

function fail(message: string): never {
  throw new Error(message);
}

function checkPackage(): void {
  const path = join(import.meta.dirname, 'node_modules', '@pkmn', 'dex', 'package.json');
  const pkg = JSON.parse(readFileSync(path, 'utf8'));
  if (pkg.version !== EXPECTED_DEX_VERSION) {
    fail(`@pkmn/dex is ${pkg.version}, expected exactly ${EXPECTED_DEX_VERSION}`);
  }
}

function plain(value: unknown, where: string): unknown {
  const text = JSON.stringify(value);
  if (text === undefined) fail(`${where}: not serializable`);
  return JSON.parse(text);
}

function entries(gens: Generations, gen: number, kind: string): unknown[] {
  const source = (gens.get(gen as any) as any)[kind] as Iterable<unknown>;
  const out: unknown[] = [];
  for (const entry of source) out.push(plain(entry, `gen ${gen} ${kind}`));
  return out;
}

function buildText(): string {
  const gens = new Generations(Dex);
  const lines: string[] = [];
  lines.push('{');
  lines.push(`"source": ${JSON.stringify({'@pkmn/dex': EXPECTED_DEX_VERSION, 'gen.ts': 'calc/src/test/gen.ts at d7a69cf'})},`);
  lines.push('"gens": {');
  GENS.forEach((gen, genIndex) => {
    const kinds: string[] = [...KINDS];
    if (gen === SPECIES_GEN) kinds.push('species');
    lines.push(`"${gen}": {`);
    kinds.forEach((kind, kindIndex) => {
      const list = entries(gens, gen, kind);
      if (list.length === 0 && kind !== 'items') fail(`gen ${gen} ${kind}: no entries`);
      lines.push(`"${kind}": [`);
      list.forEach((entry, i) => {
        lines.push(JSON.stringify(entry) + (i < list.length - 1 ? ',' : ''));
      });
      lines.push(']' + (kindIndex < kinds.length - 1 ? ',' : ''));
    });
    lines.push('}' + (genIndex < GENS.length - 1 ? ',' : ''));
  });
  lines.push('}');
  lines.push('}');
  const text = lines.join('\n') + '\n';
  JSON.parse(text);
  return text;
}

function writeAtomically(target: string, text: string): void {
  if (text.includes('\r') || text.charCodeAt(0) === 0xfeff) fail(`${target}: output must be LF without a BOM`);
  const bytes = Buffer.from(text, 'utf8');
  if (existsSync(target) && readFileSync(target).equals(bytes)) {
    console.log(`unchanged ${target}`);
    return;
  }
  mkdirSync(dirname(target), {recursive: true});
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
  writeAtomically(TARGET, buildText());
}

try {
  main();
} catch (error) {
  console.error(error instanceof Error ? error.message : error);
  process.exitCode = 1;
}
