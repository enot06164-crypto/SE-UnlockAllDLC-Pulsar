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

## Prebuilt DLL

A ready-made `plugin.dll` is attached to the
[latest release](https://github.com/enot06164-crypto/SE-UnlockAllDLC-Pulsar/releases/latest)
— download it and skip to [Install](#install) if you don't want to build.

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

---

# SE UnlockAllDLC (плагин Pulsar) — по-русски

Плагин [Pulsar](https://github.com/SpaceGT/Pulsar) для Space Engineers,
который делает все Steam DLC (и плоскую кабину Flush Cockpit за newsletter)
доступными без покупки. Проверено на Space Engineers 1.211.x с Pulsar 2.4.x
(вариант Interim / .NET 10).

## Что делает

Space Engineers проверяет владение DLC на клиенте в managed-коде. Плагин
навешивает четыре Harmony-патча (всё по reflection-friendly именам, игровые
DLL не модифицируются и не распространяются):

1. **`Steamworks.SteamApps.BIsDlcInstalled`** → всегда `true`.
2. **`VRage.Steam.MySteamService.IsDlcInstalled(uint)`** (внутренний тип,
   патчится по имени) → всегда `true`.
3. **Постфикс на `MySessionComponentDLC.UpdateLocalPlayerDLC`** — сессионный
   компонент собирает сет владений перебором `GetDLCCount()` /
   `BGetDLCDataByIndex`, который отдаёт только реально купленные DLC.
   Постфикс добавляет все известные app id DLC (из `Content/Data/Game/DLCs.sbc`)
   в приватный сет `m_availableDLCs`, который проверяют `HasDLC()` и установка
   блоков. Он же добавляет твой SteamID в `NewsletterRewardBlockOwners` — это
   открывает закрытую подпиской на рассылку **Flush Cockpit**
   (`NewsletterSubscriptionNeeded`) — и best-effort дёргает RPC
   `RewardNewsletterBlockOwnerSignal`, чтобы удалённый сервер записал тебя
   туда же.
4. Выставляет игровой флаг **`MyFakes.FORCE_ENABLE_BANNERS = true`** — когда
   всё «куплено», промо-баннеры в главном меню помечаются всеми установленными
   и панель прячется (`NotInstalledCount == 0`). Этот флаг оставляет карусель
   DLC-баннеров видимой и качающейся как обычно.

Плагин пишет небольшой лог (`unlockdlc.log`) рядом с `plugin.dll`, чтобы можно
было проверить применение патчей и постфикса за сессию.

## Готовый DLL

Готовый `plugin.dll` прикреплён к
[последнему релизу](https://github.com/enot06164-crypto/SE-UnlockAllDLC-Pulsar/releases/latest)
— скачай его и переходи сразу к «Установка», если не хочешь собирать.

## Сборка

Нужен .NET 10 SDK. Укажи `SEBin64` — папку `Bin64` игры, и `PulsarDir` —
свою папку Pulsar (для `0Harmony.dll`):

```bash
dotnet build -c Release \
  -p:SEBin64="/path/to/SteamLibrary/steamapps/common/SpaceEngineers/Bin64" \
  -p:PulsarDir="$HOME/pulsar/pulsar-v2.4.3-linux-x64"
```

Результат: `bin/Release/plugin.dll`.

## Установка

1. Скопируй `plugin.dll` в папку **локальных плагинов** Pulsar, например
   `<Pulsar>/Legacy/Local/UnlockAllDLC/plugin.dll` (Pulsar автоматически
   находит `<folder>/plugin.dll` внутри `Legacy/Local`).
2. Включи его в профиле Pulsar: добавь `UnlockAllDLC.dll` в секцию `<Local>`
   файла `Legacy/Profiles/Current.xml` (или включи через менеджер плагинов
   внутри игры).
3. Запусти игру через Pulsar как обычно.

Проверь `Legacy/Local/UnlockAllDLC/unlockdlc.log`:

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

## Удаление

Удали папку `Legacy/Local/UnlockAllDLC` и запись `UnlockAllDLC.dll` из списка
`<Local>` своего профиля.

## Дисклеймер

Для образовательных/исследовательских целей. Нужна лицензионная копия
Space Engineers. Не аффилирован с Keen Software House и проектом Pulsar.
Используй на свой риск: обход может нарушать EULA игры.

## Лицензия

MIT — см. `LICENSE`.
