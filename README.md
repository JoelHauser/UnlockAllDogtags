# Unlock All Dogtags

Unlocks every dogtag skin in SPT 5.0.x (the 4.1.x version lives on the main branch). Install it and they are all
selectable; no profile edit, no new game. Out of the box everything is
unlocked; `config.jsonc` lets you keep some of them as things to earn.

## Config

`config.jsonc` sits next to the DLL. Each category is `true` (unlocked
straight away) or `false` (left to the game). Changes apply on the next
server start.

| Setting | Dogtags | If set to `false` |
|---|---|---|
| `Edition` | EOD + Unheard (`_eod`, `_tue`) | Only EOD / Unheard / matching SPT editions get them |
| `StoryEndings` | `dogtag_story_01..04` | Locked - no in-game unlock in SPT |
| `Prestige` | `dogtag_prestige_1..6` | 1-4 unlock as you reach Prestige 1-4; 5-6 stay locked |
| `Achievements` | Rewards of achievements you can complete | Unlock when you complete the achievement |
| `Other` | Twitch, preorder, KordBreach, other mods' dogtags | Locked |

`AlwaysUnlock` / `NeverUnlock` take dogtag names or IDs and override the
categories; `NeverUnlock` wins if a dogtag is in both.

**Progression setup** - edition and ending tags right away on a Standard
profile, prestige and achievement tags earned by playing:

```jsonc
"Edition": true,
"StoryEndings": true,
"Prestige": false,
"Achievements": false,
"Other": true,
```

SPT has four prestige levels, so `dogtag_prestige_5` and `_6`
(WTT-ContentBackport) can't be earned by prestiging. Add them to
`AlwaysUnlock` if you want them anyway; WTT also hands them out through a
commando code.

Turning a category off only stops this mod granting it. Anything a profile
has already earned through the game stays unlocked, because this mod never
writes to a save.

How a dogtag is categorised: edition and story tags by name (the game
grants editions in code, not data); prestige tags if a prestige level
rewards them or their name contains `prestige`; achievement tags if an
achievement with a real completion condition rewards them. WTT's
commando-code achievements use a placeholder `Block` condition that can
never be met, so they don't count as earnable.

## What it unlocks

The `DogTags` customisation category - the dogtag model shown on your player
card and in the hideout. The mod reads the category from the live database
rather than hardcoding IDs, so it grants whatever is present, including
dogtags added by other mods.

Vanilla SPT 4.1.x ships ten, split into a default pair and four locked
variants per side:

| Dogtag | Granted to a fresh profile? |
|---|---|
| `dogtag_bear_default` | yes |
| `dogtag_usec_default` | yes |
| `dogtag_bear_eod` | **no** |
| `dogtag_usec_eod` | **no** |
| `dogtag_bear_tue` | **no** |
| `dogtag_usec_tue` | **no** |
| `dogtag_prestige_1` | **no** |
| `dogtag_prestige_2` | **no** |
| `dogtag_prestige_3` | **no** |
| `dogtag_prestige_4` | **no** |

The EOD and TUE variants normally require owning those game editions; the
four prestige variants normally require reaching the matching in-game
Prestige level. With the default config this mod grants all ten regardless.

### Dogtags added by other mods

`WTT-ContentBackport` adds eighteen more, all shipped locked
(`AvailableAsDefault: false`). This mod unlocks those too:

| Dogtag | Notes |
|---|---|
| `dogtags_twitch` | Twitch-exclusive |
| `dogtags_square_tarkov2025` | |
| `dogtags_melted_tarkov2025` | |
| `dogtag_bear_immortal` | |
| `dogtag_usec_immortal` | |
| `dogtag_bear_acolyte` | |
| `dogtag_usec_acolyte` | |
| `dogtag_prestige_5` | |
| `dogtag_prestige_6` | |
| `dogtag_story_01_and_survived` | |
| `dogtag_story_02_in_the_darkness` | |
| `dogtag_story_03_didnt_escape_from_yourself` | |
| `dogtag_story_04_for_humanity` | |
| `dogtags_blackdivision_ferrum` | KordBreach sub-pack |
| `dogtags_blackdivision_green` | KordBreach sub-pack |
| `dogtags_blackdivision_old` | KordBreach sub-pack |
| `dogtags_blackdivision_red` | KordBreach sub-pack |
| `dogtags_double` | KordBreach sub-pack |

That makes twenty-eight dogtags total when `WTT-ContentBackport` is
installed. Load order is what makes this work, same as with backgrounds:
WTT's customisation loader runs earlier in boot than this mod's
`OnLoadOrder.PostLoad`, so those entries are already in the database when
the mod runs.

Nothing outside `DogTags` is touched - backgrounds, hideout walls, floors,
ceilings, shooting-range targets, mannequin poses and gestures stay locked.

### The Twitch dogtag needed a second fix

`dogtags_twitch`'s Usec side points its `UsecTemplateId` at
`5b9b9020e7ef6f5716480215` - the *vanilla in-raid loot item* ("Army dog tag"),
not a purpose-made clone like every other dogtag in the game (including its
own Bear side) gets. That item ships with `ExaminedByDefault: false`, since
it's meant to be identified by looting one in a raid. Unlocking the
customisation slot alone left it rendering as "Unknown item" on any profile
that had never picked one up.

The mod also walks every dogtag's `UsecTemplateId`/`BearTemplateId` and flips
`ExaminedByDefault` to `true` on the backing item template wherever it's
off. This is a WTT-ContentBackport data bug, not something specific to this
one ID - the fix is general, so it self-heals any future dogtag shipped the
same way.

## How it works

`CustomizationController.GetCustomisationStorage` returns:

    clone(templateTable.CustomisationStorage) + profile.CustomisationUnlocks

The first list is a shared template served to every profile on every request.
The mod appends the missing dogtags to it at `OnLoadOrder.PostLoad`.

That means:

- **No save file is ever written.** Existing profiles are covered too.
- **Uninstalling re-locks them.** Nothing is left behind in your profile.

## Building

Requires the **.NET 10 SDK** (the server targets `net10.0`).

Note: the .NET 10 SDK on this machine is a **user-local install** at
`%USERPROFILE%\.dotnet`, which is *not* on PATH — a bare `dotnet` resolves to
`C:\Program Files\dotnet` and only has SDK 8, which fails with `NETSDK1045`.
Invoke it by full path:

    & "$env:USERPROFILE\.dotnet\dotnet.exe" build -c Release -p:SPTPath="H:\SPT4.1.X"

Build and copy straight into the install:

    & "$env:USERPROFILE\.dotnet\dotnet.exe" build -c Release -p:SPTPath="H:\SPT4.1.X" -p:DeployToSPT=true

Produce a drop-in zip in `dist\`:

    & "$env:USERPROFILE\.dotnet\dotnet.exe" build -c Release -p:SPTPath="H:\SPT4.1.X" -t:PackageRelease

## Installing

Copy `UnlockAllDogtags.dll` and `config.jsonc` to:

    <SPT install>\SPT_Runtime\user\mods\UnlockAllDogtags\

Server-side only — there is no client plugin, so the 4.1.3 plugin version gate
does not apply.
