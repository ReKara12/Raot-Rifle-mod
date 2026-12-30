// this mod is made by EfendiRe
using System;
using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace RaotRifle
{
	[BepInPlugin("com.efendire.raotrifle", "RaotRifle", RifleVersion.Text)]
	public class Mod : BasePlugin
	{
		internal static new MelonLogger.Instance Log;

		public override void Load()
		{
			Log = new MelonLogger.Instance(base.Log);
			try
			{
				ModRunner.Instance = AddComponent<ModRunner>();
				Startup.Load(Path.GetDirectoryName(typeof(Mod).Assembly.Location));
			}
			catch (Exception e)
			{
				Log.Error("Could not load the rifle data: " + e);
				return;
			}
			Startup.Patch(new Harmony("com.efendire.raotrifle"));
			try
			{
				LinuxHooks.Apply();
			}
			catch (Exception e)
			{
				Log.Error("Linux hooks failed: " + e);
			}
		}
	}

	public class ModRunner : MonoBehaviour
	{
		internal static ModRunner Instance;

		public ModRunner(IntPtr ptr)
			: base(ptr)
		{
		}

		private void Update()
		{
			RifleCard.Update();
			RifleVersion.Update();
		}
	}
}
