# Unlock All Dogtags

Unlocks every dogtag skin in SPT 4.1.x. Install it and they are all
selectable; no profile edit, no new game, no config.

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
Prestige level. This mod grants all ten regardless.

Nothing outside `DogTags` is touched - backgrounds, hideout walls, floors,
ceilings, shooting-range targets, mannequin poses and gestures stay locked.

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

Copy `UnlockAllDogtags.dll` to:

    <SPT install>\SPT_Runtime\user\mods\UnlockAllDogtags\

Server-side only — there is no client plugin, so the 4.1.3 plugin version gate
does not apply.
