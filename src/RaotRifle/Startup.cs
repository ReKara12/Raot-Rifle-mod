// this mod is made by EfendiRe
using System;
using UnhollowerRuntimeLib;

namespace RaotRifle
{
	internal static class Startup
	{
		public static void Load(string dataDir)
		{
			Mod.Log.Msg("this mod is made by EfendiRe");
			ClassInjector.RegisterTypeInIl2Cpp<RifleRig>();
			ClassInjector.RegisterTypeInIl2Cpp<RifleTracer>();
			RifleAssets.Load(dataDir);
			RifleAnim.Load();
			RifleSounds.Load(dataDir);
		}

		public static void Patch(HarmonyLib.Harmony harmony)
		{
			try
			{
				BoolMarshalFix.Apply(harmony);
				ProjectileRequestHook.Apply();
			}
			catch (Exception e)
			{
				Mod.Log.Error("Hook failed: " + e);
			}
			// One at a time, so a failure does not stop the others.
			int count = 0;
			foreach (Type type in typeof(Startup).Assembly.GetTypes())
			{
				if (type.GetCustomAttributes(typeof(HarmonyLib.HarmonyPatch), false).Length == 0)
				{
					continue;
				}
				try
				{
					harmony.CreateClassProcessor(type).Patch();
					count++;
				}
				catch (Exception e)
				{
					Mod.Log.Error("Patch failed: " + type.Name + ": " + (e.InnerException ?? e).Message);
				}
			}
			Mod.Log.Msg($"Patches applied: {count}");
		}
	}
}
