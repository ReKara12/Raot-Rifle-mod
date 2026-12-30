// this mod is made by EfendiRe
using System;
using System.Linq;
using System.Runtime.InteropServices;
using BepInEx.Preloader.Core.Patching;
using HarmonyLib;
using Il2CppInterop.Common.XrefScans;

namespace RaotRifle.LinuxFix
{
	// Il2CppInterop finds the game's functions by following calls. In RAOT's Linux build two of these searches
	// end in the system's mutex functions, and hooking those crashes the game.
	[PatcherPluginInfo("com.efendire.raotrifle.linuxfix", "RaotRifle Linux fix", "1.1.1")]
	public class LinuxFix : BasePatcher
	{
		public override void Initialize()
		{
			var harmony = new Harmony("com.efendire.raotrifle.linuxfix");
			Detours.Install(harmony);
			Type typeInfoHook = AccessTools.TypeByName("Il2CppInterop.Runtime.Injection.Hooks.MetadataCache_GetTypeInfoFromTypeDefinitionIndex_Hook");
			harmony.Patch(AccessTools.Method(typeInfoHook, "FindTargetMethod"), prefix: new HarmonyMethod(typeof(LinuxFix), nameof(FindTypeInfo)));
			harmony.Patch(AccessTools.Method(Helpers, "Setup"), prefix: new HarmonyMethod(typeof(LinuxFix), nameof(SkipDefaultValueHook)));
		}

		private static Type Helpers => AccessTools.TypeByName("Il2CppInterop.Runtime.Injection.InjectorHelpers");

		// The compiler inlined this function, and only mods with their own enums need the hook.
		private static void SkipDefaultValueHook()
		{
			object hook = AccessTools.Field(Helpers, "GetFieldDefaultValueHook").GetValue(null);
			AccessTools.Field(hook.GetType().BaseType, "_isApplied").SetValue(hook, true);
		}

		// il2cpp_image_get_class jumps straight to it; the search goes one call too deep.
		private static bool FindTypeInfo(ref IntPtr __result)
		{
			IntPtr game = NativeLibrary.Load("GameAssembly", typeof(Il2CppInterop.Runtime.IL2CPP).Assembly, null);
			__result = XrefScannerLowLevel.JumpTargets(NativeLibrary.GetExport(game, "il2cpp_image_get_class")).First();
			return false;
		}
	}
}
