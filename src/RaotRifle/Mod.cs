// this mod is made by EfendiRe
using System;
using System.IO;
using MelonLoader;

#if HOST
[assembly: MelonInfo(typeof(RaotRifle.Mod), "RaotRifle Host", RaotRifle.RifleVersion.Text, "EfendiRe")]
#else
[assembly: MelonInfo(typeof(RaotRifle.Mod), "RaotRifle", RaotRifle.RifleVersion.Text, "EfendiRe")]
#endif
[assembly: MelonGame("RoarkInc", "raot")]
[assembly: HarmonyDontPatchAll]

namespace RaotRifle
{
	public class Mod : MelonMod
	{
		internal static MelonLogger.Instance Log;

		public override void OnInitializeMelon()
		{
			Log = LoggerInstance;
			try
			{
				Startup.Load(Path.Combine(MelonUtils.GameDirectory, "Mods", "RaotRifle"));
			}
			catch (Exception e)
			{
				Log.Error("Could not load the rifle data: " + e);
				return;
			}
			Startup.Patch(HarmonyInstance);
		}

		public override void OnUpdate()
		{
			RifleCard.Update();
			RifleVersion.Update();
		}
	}
}
