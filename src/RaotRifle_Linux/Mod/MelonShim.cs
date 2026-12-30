// this mod is made by EfendiRe
// The parts of MelonLoader and Unhollower the shared source uses, on top of BepInEx and Il2CppInterop.
global using Il2CppInterop.Runtime;
global using Il2CppInterop.Runtime.Attributes;
global using Il2CppInterop.Runtime.Injection;
global using Il2CppInterop.Runtime.InteropTypes;
global using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections;
using System.Reflection;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP.Utils;
using Il2CppInterop.Common;

namespace MelonLoader
{
	internal static class MelonLogger
	{
		internal sealed class Instance
		{
			private readonly ManualLogSource log;

			public Instance(ManualLogSource source)
			{
				log = source;
			}

			public void Msg(string text) => log.LogInfo(text);

			public void Warning(string text) => log.LogWarning(text);

			public void Error(string text) => log.LogError(text);
		}
	}

	internal static class MelonCoroutines
	{
		public static object Start(IEnumerator routine) => RaotRifle.ModRunner.Instance.StartCoroutine(routine);
	}
}

namespace UnhollowerBaseLib
{
	internal static class UnhollowerUtils
	{
		public static FieldInfo GetIl2CppMethodInfoPointerFieldForGeneratedMethod(MethodBase method) => Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(method);
	}
}

namespace UnhollowerBaseLib.Attributes
{
}

namespace UnhollowerRuntimeLib
{
}

namespace RaotRifle
{
	// Il2CppInterop already passes bool as one byte.
	internal static class BoolMarshalFix
	{
		public static void Apply(HarmonyLib.Harmony harmony)
		{
		}
	}
}

namespace UnityEngine
{
	internal static class Il2CppAssetBundleManager
	{
		private delegate IntPtr LoadFromFileCall(IntPtr path, uint crc, ulong offset);

		public static Il2CppAssetBundle LoadFromFile(string path)
		{
			var load = IL2CPP.ResolveICall<LoadFromFileCall>("UnityEngine.AssetBundle::LoadFromFile_Internal(System.String,System.UInt32,System.UInt64)");
			IntPtr bundle = load(IL2CPP.ManagedStringToIl2Cpp(path), 0u, 0uL);
			return (bundle != IntPtr.Zero) ? new Il2CppAssetBundle(bundle) : null;
		}
	}

	internal sealed class Il2CppAssetBundle
	{
		private delegate IntPtr LoadAssetCall(IntPtr bundle, IntPtr name, IntPtr type);

		private readonly Object bundle;

		private readonly LoadAssetCall load = IL2CPP.ResolveICall<LoadAssetCall>("UnityEngine.AssetBundle::LoadAsset_Internal(System.String,System.Type)");

		public Il2CppAssetBundle(IntPtr pointer)
		{
			bundle = new Object(pointer);
		}

		public T LoadAsset<T>(string name) where T : Object
		{
			IntPtr asset = load(bundle.Pointer, IL2CPP.ManagedStringToIl2Cpp(name), Il2CppType.Of<T>().Pointer);
			return (asset != IntPtr.Zero) ? new Object(asset).Cast<T>() : null;
		}
	}
}
