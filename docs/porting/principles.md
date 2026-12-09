[Contents](README.md)

# Principles

| Rule | In practice |
|---|---|
| A port, not a rewrite | upstream's structure is kept even where C# has a better pattern; each C# file diffs against its TypeScript file |
| Upstream names | members keep their camelCase spelling ([Naming](naming.md)) |
| Upstream comments | carried verbatim at the matching lines; the port adds none of its own |
| Data tables | generated from the npm package's runtime tables; only the hand-written halves of `data/*.ts` are ported ([Data generator](data-generator.md)) |
| Proof | upstream's Jest suite, ported to NUnit 4 in Jest's shape ([Test port](tests.md)) |
| JavaScript behavior | reproduced where C# differs, through [`JS`](js-helpers.md) and the mapping pages |
| `undefined` at run time | the port produces what that `undefined` becomes where it is used: `null`, `NaN`, or a skipped branch |
| Releases | tagged with the npm version they port, `v0.12.0` first |

## Departures

A departure exists only where C# cannot express the upstream construct. [Hard constructs](hard-constructs.md) lists every one.
