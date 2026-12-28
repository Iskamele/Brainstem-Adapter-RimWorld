# Brainstem Adapter

A RimWorld 1.7 mod: an implant that ends stuns early and gives a time of immunity after them. English and Ukrainian.

| Level | A stun lasts up to | Immunity after it |
|---|---|---|
| 1 | 3 s | 6 s |
| 2 | 2 s | 12 s |
| 3 | 1 s | 20 s |

Each level takes one more adapter, made at the fabrication bench from a dead mechanoid, 20 plasteel and 2 advanced components. Research: brainstem adapter, after bionic replacements. EMP gives the bearer brain shock.

The numbers are in `mod/1.7/Defs/BrainstemAdapter.xml`.

```bash
dotnet build src/BrainstemAdapter -c Release   # into mod/1.7/Assemblies
dotnet test src/BrainstemAdapter.Tests
zsh tools/verify.sh                            # in the game, on a test map (macOS)
```
