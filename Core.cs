using System;
using System.Reflection;
using HarmonyLib;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(AvatarStickerLimit.Core), "AvatarStickerLimit", "1.0.0", "XingMang")]
[assembly: MelonGame(null, null)]

namespace AvatarStickerLimit
{
    /// <summary>
    /// Raises the per-item sticker cap from the hard-coded 100 to 500.
    ///
    /// The cap lives in `Project.CustomizedAvatarItemScene.CustomizedAvatarItemConst.MaxStickerCountPerItem`
    /// (a `const`, so it is inlined into every use). Two places matter:
    ///   * `CustomizedAvatarItemEditSession.get_CanAddSticker` - the gate (`cmp eax, 0x64` -> `count < 100`);
    ///   * `StickerCountBehaviour.Refresh` - the "N / 100" label (also hard-codes 0x64).
    /// We postfix the gate so adding is always allowed, and rewrite the "/ 100" part of the label to "/ 500".
    /// </summary>
    public class Core : MelonMod
    {
        internal const int MaxStickers = 500;

        private static HarmonyLib.Harmony _harmony;
        private static bool _patched;
        private static int _retry;

        public override void OnInitializeMelon()
        {
            try { _harmony = new HarmonyLib.Harmony("com.xingmang.avatarstickerlimit"); } catch { }
        }

        public override void OnUpdate()
        {
            if (_patched || _harmony == null || _retry++ > 600) return;
            try { TryPatch(); } catch { }
        }

        private static void TryPatch()
        {
            MethodInfo gate = FindMethod("CustomizedAvatarItemEditSession", "get_CanAddSticker");
            MethodInfo refresh = FindMethod("StickerCountBehaviour", "Refresh");
            if (gate == null || refresh == null) return;

            MethodInfo postGate = typeof(Core).GetMethod(nameof(CanAddStickerPostfix), BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo postRefresh = typeof(Core).GetMethod(nameof(StickerCountRefreshPostfix), BindingFlags.Static | BindingFlags.NonPublic);

            if (!IsPatched(gate)) _harmony.Patch(gate, postfix: new HarmonyMethod(postGate));
            if (!IsPatched(refresh)) _harmony.Patch(refresh, postfix: new HarmonyMethod(postRefresh));

            _patched = true;
            MelonLogger.Msg("[AvatarStickerLimit] patched get_CanAddSticker + StickerCountBehaviour.Refresh (cap 100 -> " + MaxStickers + ")");
        }

        /// <summary>Always allow adding a sticker (the list is dynamic; no array cap).</summary>
        private static void CanAddStickerPostfix(ref bool __result)
        {
            __result = true;
        }

        /// <summary>Rewrite the rendered "N / 100" label's cap to 500 (Refresh runs whenever the count changes).</summary>
        private static void StickerCountRefreshPostfix(object __instance)
        {
            try
            {
                Component comp = __instance as Component;
                if (comp == null) return;
                TMP_Text[] texts = comp.GetComponentsInChildren<TMP_Text>(true);
                if (texts == null) return;
                foreach (TMP_Text t in texts)
                {
                    if (t == null) continue;
                    string s;
                    try { s = t.text; } catch { continue; }
                    if (string.IsNullOrEmpty(s)) continue;
                    int idx = s.LastIndexOf("100", StringComparison.Ordinal);
                    if (idx < 0) continue;
                    try { t.text = s.Substring(0, idx) + MaxStickers + s.Substring(idx + 3); } catch { }
                }
            }
            catch { }
        }

        private static bool IsPatched(MethodBase m)
        {
            try
            {
                var pi = HarmonyLib.Harmony.GetPatchInfo(m);
                if (pi == null) return false;
                foreach (var p in pi.Postfixes) if (p.owner == "com.xingmang.avatarstickerlimit") return true;
            }
            catch { }
            return false;
        }

        private static MethodInfo FindMethod(string typeName, string methodName)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types; }
                catch { continue; }
                if (types == null) continue;
                foreach (Type t in types)
                {
                    if (t == null || t.Name != typeName) continue;
                    MethodInfo m = t.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m != null) return m;
                }
            }
            return null;
        }
    }
}
