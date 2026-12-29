using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace StSValoMod.StSValoModCode.Core;

// BaseLib 3.4.10 does not mark auto-converted merchant scenes as factory-created.
// Both methods assume the first child is a SpineSprite.
[HarmonyPatch]
internal static class StaticMerchantVisual
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods() =>
    [
        AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready)),
        AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation))
    ];

    [HarmonyPrefix]
    private static bool RunSpineAnimation(NMerchantCharacter __instance) =>
        __instance.GetChildCount() == 0 || !__instance.GetChild(0).IsInGroup("StSValoModStaticMerchant");
}
