# Stun Resistance Implant: Brainstem Adapter

![Stun Resistance](mod/About/Preview.png)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865492777)

A RimWorld 1.7 mod: an implant that ends stuns early and gives a time of immunity after them. English, Ukrainian and ten more languages: Simplified and Traditional Chinese, Japanese, Korean, German, French, Spanish, Brazilian Portuguese, Polish and Turkish. The ten have not been checked by native speakers; corrections are welcome.

| Level | A stun lasts up to | Immunity after it | Surgeon's Medicine |
|---|---|---|---|
| 1 | 3 s | 5 s | 8 |
| 2 | 2 s | 10 s | 12 |
| 3 | 1 s | 15 s | 16 |

Each level takes one more adapter, made at the fabrication bench from a dead mechanoid, 20 plasteel and 2 advanced components. Research: brainstem adapter, after bionic replacements. Installed and upgraded by surgery, never removed. EMP gives the bearer brain shock.

The numbers are in `mod/1.7/Defs/BrainstemAdapter.xml`. There are no settings on purpose, and the balance may change in updates.

```bash
dotnet build src/BrainstemAdapter -c Release   # into mod/1.7/Assemblies
dotnet test src/BrainstemAdapter.Tests
zsh tools/verify.sh                            # in the game, on a test map (macOS)
```

`tools/verify.sh` runs four steps: the game without DLC, with all of them, a saved colony loaded again, and the same colony without the mod. `zsh tools/verify.sh full` takes the player's own mod list.

`python3 art/make.py` makes the icon and the preview from `art/cover.png`. Texts for the Workshop are in `workshop/`.

MIT licence.
