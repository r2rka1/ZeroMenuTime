using System.Reflection;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace ZeroMenuTime
{
    /// <summary>
    /// A trader's Services tab (Ragman's clothing, Therapist's treatment) is made for the menus: in a
    /// raid it fails while opening, shows nothing, and leaves the tab bar refusing every click until
    /// the game is restarted. In a raid the tab is greyed out, as the game does for a trader with no services.
    /// </summary>
    public class NoServicesInRaidPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ServicesScreen), nameof(ServicesScreen.CheckAvailableServices));
        }

        [PatchPostfix]
        public static void Postfix(ref bool __result)
        {
            if (LocalTrade.Active)
            {
                __result = false;
            }
        }
    }

    /// <summary>A tab bar left locked by an earlier failure is unlocked whenever the trader screen opens.</summary>
    public class TraderTabsUnlockPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(TraderScreensGroup), nameof(TraderScreensGroup.Show), new[] { typeof(TraderScreensGroup.TraderScreenController) });
        }

        [PatchPrefix]
        public static void Prefix(TraderScreensGroup __instance)
        {
            try
            {
                var tabs = Traverse.Create(__instance).Field("_tabsHeader").GetValue();
                if (tabs != null)
                {
                    Traverse.Create(tabs).Field("_isChangingSelection").SetValue(false);
                }
            }
            catch (System.Exception)
            {
            }
        }
    }
}
