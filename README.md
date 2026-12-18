# SE UnlockAllDLC (Pulsar plugin)

A [Pulsar](https://github.com/SpaceGT/Pulsar) plugin for Space Engineers that
makes all Steam DLCs (and the newsletter-gated Flush Cockpit) usable without
owning them. Tested with Space Engineers 1.211.x on Pulsar 2.4.x (Interim /
.NET 10 flavour).

## What it does

Space Engineers checks DLC ownership client-side in managed code. The plugin
applies four Harmony patches (all by reflection-friendly names, no game DLLs
are modified or redistributed):

1. **`Steamworks.SteamApps.BIsDlcInstalled`** → always `true`.
2. **`VRage.Steam.MySteamService.IsDlcInstalled(uint)`** (internal type,
   patched by name) → always `true`.
3. **Postfix on `MySessionComponentDLC.UpdateLocalPlayerDLC`** — the session
   component builds its owned-set by enumerating `GetDLCCount()` /
   `BGetDLCDataByIndex`, which only yields really-owned DLCs. The postfix adds
   every known DLC app id (from `Content/Data/Game/DLCs.sbc`) to the private
   `m_availableDLCs` set that `HasDLC()` / block placement checks. It also adds
   your SteamID to `NewsletterRewardBlockOwners`, which unlocks the
   newsletter-gated **Flush Cockpit** (`NewsletterSubscriptionNeeded`), and
   best-effort fires the `RewardNewsletterBlockOwnerSignal` RPC so a remote
   server records you too.
4. Sets the game's own **`MyFakes.FORCE_ENABLE_BANNERS = true`** — with
   everything "owned", the main-menu promo banners would all be marked
   Installed and the panel would hide (`NotInstalledCount == 0`). This keeps
   the DLC promo carousel visible and downloading as usual.

The plugin writes a small log (`unlockdlc.log`) next to `plugin.dll` so you
can verify the patches and the per-session postfix application.

## Build

Requires the .NET 10 SDK. Point `SEBin64` at the game's `Bin64` folder and
`PulsarDir` at your Pulsar folder (for `0Harmony.dll`):

```bash
dotnet build -c Release \
  -p:SEBin64="/path/to/SteamLibrary/steamapps/common/SpaceEngineers/Bin64" \
  -p:PulsarDir="$HOME/pulsar/pulsar-v2.4.3-linux-x64"
```

Output: `bin/Release/plugin.dll`.

## Install

1. Copy `plugin.dll` into your Pulsar **local plugins** folder, e.g.
   `<Pulsar>/Legacy/Local/UnlockAllDLC/plugin.dll` (Pulsar auto-discovers
   `<folder>/plugin.dll` under `Legacy/Local`).
2. Enable it in your Pulsar profile: add `UnlockAllDLC.dll` to the `<Local>`
   section of `Legacy/Profiles/Current.xml` (or toggle it in-game via the
   Pulsar plugin manager).
3. Launch the game through Pulsar as usual.

Verify in `Legacy/Local/UnlockAllDLC/unlockdlc.log`:

```
Init called
patched SteamApps.BIsDlcInstalled
patched MySteamService.IsDlcInstalled
patched MySessionComponentDLC.UpdateLocalPlayerDLC
MyFakes.FORCE_ENABLE_BANNERS = true (DLC promo banners stay visible)
Init done
postfix: added N DLC ids, set size now 24
postfix: added self (<your steamid>) to NewsletterRewardBlockOwners
```

## Uninstall

Remove the `Legacy/Local/UnlockAllDLC` folder and the `UnlockAllDLC.dll`
entry from your profile's `<Local>` list.

## Disclaimer

For educational/research purposes. You must own a legitimate copy of Space
Engineers to use this. Not affiliated with Keen Software House or the Pulsar
project. Use at your own risk; circumvention may violate the game's EULA.

## License

MIT — see `LICENSE`.
