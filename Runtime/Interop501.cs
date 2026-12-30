using UnityEngine;
using Il2CppInterop.Runtime.Injection;

internal static class Plugin
{
    internal static T Attach<T>(GameObject owner) where T : MonoBehaviour
    {
        if (!ClassInjector.IsTypeRegisteredInIl2Cpp<T>())
            ClassInjector.RegisterTypeInIl2Cpp<T>();
        return owner.AddComponent<T>();
    }
}
