using System;
using HarmonyLib;

// Hidden parts of the game that the mod reads by name. After an update of the game a name may be gone: then only what needs it does nothing, instead of the whole mod not starting.
static class Soft
{
    static class Empty<T, F> { static F nothing; public static ref F Get(T of) { nothing = default(F); return ref nothing; } }
    public static AccessTools.FieldRef<T, F> Ref<T, F>(string name) where T : class
    {
        try { var r = AccessTools.FieldRefAccess<T, F>(name); if (r != null) return r; } catch (Exception e) { UnityEngine.Debug.LogError("XF mod: " + typeof(T).Name + "." + name + " is not there any more: " + e.Message); } return Empty<T, F>.Get;
    }
    public static D Call<D>(System.Reflection.MethodInfo m) where D : class { try { return m == null ? null : Delegate.CreateDelegate(typeof(D), m) as D; } catch { return null; } }
}
