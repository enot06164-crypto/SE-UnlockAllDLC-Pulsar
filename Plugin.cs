using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Steamworks;
using VRage.Plugins;

namespace UnlockAllDLCSE
{
    /// <summary>
    /// Unlocks every Space Engineers Steam DLC without owning it. Pulsar plugin.
    ///
    /// 1. Steamworks.NET SteamApps.BIsDlcInstalled -> always true. This is the
    ///    Steamworks call behind Keen's MySteamService.IsDlcInstalled(uint).
    /// 2. VRage.Steam.MySteamService.IsDlcInstalled(uint) -> always true
    ///    (patched by name; the type is internal).
    /// 3. Postfix on Sandbox.Game.SessionComponents.MySessionComponentDLC
    ///    .UpdateLocalPlayerDLC: the session component builds its owned-set by
    ///    enumerating SteamApps.GetDLCCount()/BGetDLCDataByIndex, which only
    ///    yields really-owned DLCs. The postfix adds every known DLC app id
    ///    (from Content/Data/Game/DLCs.sbc) to the private m_availableDLCs set
    ///    that HasDLC()/block placement checks against.
    /// </summary>
    public class Main : IPlugin, IDisposable
    {
        // All DLC app ids from Content/Data/Game/DLCs.sbc (game version 1.211+).
        private static readonly uint[] DlcAppIds =
        {
            573160,     // DeluxeEdition
            999999990,  // PreorderPack
            999999991,  // CompleteEdition
            1049790,    // DecorativeBlocks
            1084680,    // StylePack
            1135960,    // Economy
            1167910,    // DecorativeBlocks2
            1241550,    // Frostbite
            1307680,    // SparksOfTheFuture
            1374610,    // ScrapRace
            1475830,    // Warfare1
            1676100,    // HeavyIndustry
            1783760,    // Warfare2
            1958640,    // Automatons
            2504720,    // DecorativeBlocks3
            2569770,    // Anniversary
            2914120,    // Signal
            3066290,    // Contact
            3601770,    // Fieldwork
            3858380,    // ApexSurvival
            4116960,    // CoreSystems
            4502100,    // Economy2
            4835530,    // Prosperity
            5070970,    // Warfare3
        };

        public void Init(object gameInstance)
        {
            Log("Init called");
            var harmony = new Harmony("enot.se.unlockalldlc");

            // 1) Steamworks.NET layer.
            try
            {
                MethodInfo m = AccessTools.Method(typeof(SteamApps), nameof(SteamApps.BIsDlcInstalled));
                harmony.Patch(m,
                    prefix: new HarmonyMethod(AccessTools.Method(typeof(Main), nameof(BIsDlcInstalledPrefix))));
                Log("patched SteamApps.BIsDlcInstalled");
            }
            catch (Exception e)
            {
                Log("FAILED SteamApps.BIsDlcInstalled: " + e);
            }

            // 2) Keen's internal service (delegates to the one above; belt & braces).
            try
            {
                Type steamService = FindType("VRage.Steam.MySteamService");
                MethodInfo m = steamService != null ? AccessTools.Method(steamService, "IsDlcInstalled") : null;
                if (m != null)
                {
                    harmony.Patch(m,
                        prefix: new HarmonyMethod(AccessTools.Method(typeof(Main), nameof(IsDlcInstalledPrefix))));
                    Log("patched MySteamService.IsDlcInstalled");
                }
                else
                {
                    Log("MySteamService.IsDlcInstalled not found (SteamApps patch still active)");
                }
            }
            catch (Exception e)
            {
                Log("FAILED MySteamService.IsDlcInstalled: " + e);
            }

            // 3) Session owned-set seeding.
            try
            {
                Type sessionDlc = FindType("Sandbox.Game.SessionComponents.MySessionComponentDLC");
                MethodInfo m = sessionDlc != null ? AccessTools.Method(sessionDlc, "UpdateLocalPlayerDLC") : null;
                if (m != null)
                {
                    harmony.Patch(m,
                        postfix: new HarmonyMethod(AccessTools.Method(typeof(Main), nameof(UpdateLocalPlayerDLCPostfix))));
                    Log("patched MySessionComponentDLC.UpdateLocalPlayerDLC");
                }
                else
                {
                    Log("MySessionComponentDLC.UpdateLocalPlayerDLC not found");
                }
            }
            catch (Exception e)
            {
                Log("FAILED MySessionComponentDLC.UpdateLocalPlayerDLC: " + e);
            }

            // 4) Keep the main-menu DLC promo banners visible. With everything
            //    "owned", MyGuiControlDLCBanners.UpdateData marks every banner
            //    Installed, NotInstalledCount drops to 0 and the panel hides.
            //    The game's own FORCE_ENABLE_BANNERS fake forces all banners
            //    Enabled with PackageID=0 (status Offline), which keeps the
            //    panel visible and downloading/showing promos as usual.
            try
            {
                Type fakes = FindType("Sandbox.Engine.Utils.MyFakes");
                FieldInfo f = fakes != null ? AccessTools.Field(fakes, "FORCE_ENABLE_BANNERS") : null;
                if (f != null)
                {
                    f.SetValue(null, true);
                    Log("MyFakes.FORCE_ENABLE_BANNERS = true (DLC promo banners stay visible)");
                }
                else
                {
                    Log("MyFakes.FORCE_ENABLE_BANNERS not found");
                }
            }
            catch (Exception e)
            {
                Log("FAILED MyFakes.FORCE_ENABLE_BANNERS: " + e);
            }

            Log("Init done");
        }

        public void Update()
        {
        }

        public void Dispose()
        {
        }

        private static bool BIsDlcInstalledPrefix(AppId_t appID, ref bool __result)
        {
            __result = true;
            return false;
        }

        private static bool IsDlcInstalledPrefix(uint dlcId, ref bool __result)
        {
            __result = true;
            return false;
        }

        private static void UpdateLocalPlayerDLCPostfix(object __instance)
        {
            try
            {
                FieldInfo field = AccessTools.Field(__instance.GetType(), "m_availableDLCs");
                if (field == null)
                {
                    Log("postfix: m_availableDLCs field not found");
                    return;
                }

                if (!(field.GetValue(__instance) is HashSet<uint> available))
                {
                    Log("postfix: m_availableDLCs is not HashSet<uint>");
                    return;
                }

                int added = 0;
                foreach (uint id in DlcAppIds)
                {
                    if (available.Add(id))
                        added++;
                }

                Log("postfix: added " + added + " DLC ids, set size now " + available.Count);

                // Newsletter-gated blocks (e.g. the Flush Cockpit) are checked
                // BEFORE DLC ownership: HasDefinitionDLC returns false unless
                // the player's SteamID is in NewsletterRewardBlockOwners.
                // That list is normally filled by the RewardNewsletterBlockOwner
                // RPC after a real newsletter signup. Add ourselves directly
                // (local/listen-server unlock) and best-effort fire the same
                // RPC so a remote server records us too.
                try
                {
                    FieldInfo nlField = AccessTools.Field(__instance.GetType(), "NewsletterRewardBlockOwners");
                    ulong myId = ResolveMySteamId();
                    if (nlField != null && nlField.GetValue(__instance) is List<ulong> owners && myId != 0)
                    {
                        if (!owners.Contains(myId))
                        {
                            owners.Add(myId);
                            Log("postfix: added self (" + myId + ") to NewsletterRewardBlockOwners");
                        }
                        else
                        {
                            Log("postfix: already in NewsletterRewardBlockOwners");
                        }
                    }
                    else
                    {
                        Log("postfix: newsletter list/id unavailable (field=" + (nlField != null) + ", id=" + myId + ")");
                    }

                    try
                    {
                        MethodInfo signal = AccessTools.Method(__instance.GetType(), "RewardNewsletterBlockOwnerSignal");
                        signal?.Invoke(null, null);
                    }
                    catch (Exception se)
                    {
                        Log("postfix: newsletter signal invoke skipped: " + se.Message);
                    }
                }
                catch (Exception ne)
                {
                    Log("postfix: newsletter part FAILED: " + ne);
                }
            }
            catch (Exception e)
            {
                Log("postfix FAILED: " + e);
            }
        }

        private static ulong ResolveMySteamId()
        {
            try
            {
                Type svc = FindType("Sandbox.Engine.Networking.MyGameService");
                if (svc == null)
                    return 0;

                foreach (string propName in new[] { "UserId", "OnlineUserId" })
                {
                    PropertyInfo p = AccessTools.Property(svc, propName);
                    if (p != null && p.PropertyType == typeof(ulong) &&
                        p.GetValue(null) is ulong v && v != 0)
                        return v;
                }
            }
            catch
            {
                // fall through
            }

            return 0;
        }

        private static Type FindType(string fullName)
        {
            Type t = AccessTools.TypeByName(fullName);
            if (t != null)
                return t;

            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    t = asm.GetType(fullName);
                    if (t != null)
                        return t;
                }
                catch
                {
                    // ignored: probing loaded assemblies only
                }
            }

            return null;
        }

        private static void Log(string message)
        {
            try
            {
                string dir = Path.GetDirectoryName(typeof(Main).Assembly.Location);
                string path = !string.IsNullOrEmpty(dir)
                    ? Path.Combine(dir, "unlockdlc.log")
                    : "unlockdlc.log";
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + "\n");
            }
            catch
            {
                // logging must never break the game
            }
        }
    }
}
