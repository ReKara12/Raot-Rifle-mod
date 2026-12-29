// this mod is made by EfendiRe
using System;
using System.IO;
using AoTGameData;
using AoTGameEngine;
using AoTGameEngine.Audio;
using AoTGameEngine.Effects;
using UnhollowerBaseLib;
using UnityEngine;

namespace RaotRifle
{
	internal static partial class RifleSounds
	{
		private const float ShotVolume = 0.75f;

		private const float ShotDistance = 220f;

		private const float BoltVolume = 0.5f;

		private const float BoltDistance = 65f;

		private static string directory;

		private static SoundDef shot;

		private static SoundDef bolt;

		private static SoundDef handling;

		public static SoundDef Shot => shot ?? (shot = Create(SoundUtils.Names.WeaponGunShoot, "Shot", "rifle_shot", ShotVolume, ShotDistance));

		public static SoundDef Bolt => bolt ?? (bolt = Create(SoundUtils.Names.WeaponGun, "Reload", "rifle_bolt", BoltVolume, BoltDistance));

		public static SoundDef Handling => handling ?? (handling = Create(SoundUtils.Names.WeaponGun, "Handling"));

		public static void Load(string dir)
		{
			directory = dir;
		}

		// Loading takes a moment, so it happens when a rifle is equipped.
		public static void Prepare()
		{
			_ = Shot;
			_ = Bolt;
			_ = Handling;
		}

		public static void PlayShot(Vector3 position, Transform shooter)
		{
			if (shooter != null)
			{
				Follow(Shot, 0, shooter);
			}
			else
			{
				MonoSingleton<SoundPlayer>.Instance.PlaySound(Shot, 0, position);
			}
		}

		public static void PlayReload(Transform source)
		{
			Follow(Bolt, 0, source);
		}

		public static bool PlayHandling(WeaponAction action, Transform source)
		{
			return Follow(Handling, SoundUtils.ApgGunActionToClipSet(action), source);
		}

		private static bool Follow(SoundDef def, int clipSet, Transform source)
		{
			return MonoSingleton<SoundPlayer>.Instance.PlaySound(def, clipSet, default(Vector3), default(Quaternion), source, true);
		}

		private static SoundDef Create(string template, string group, string file = null, float volume = 1f, float distance = 0f)
		{
			SoundDef def = RifleAssets.Keep(UnityEngine.Object.Instantiate(DataDefManager.GetSoundDef(template)));
			if (file != null)
			{
				def.Name = file;
				def.MaxDistance = distance;
				ClipSet set = new ClipSet();
				set.name = file;
				set.clips = new Il2CppReferenceArray<AudioClip>(new[] { ReadWav(Path.Combine(directory, file + ".wav"), file) });
				set.useVolumeOverride = true;
				set.Volume = volume;
				def.ClipSets = new Il2CppReferenceArray<ClipSet>(new[] { set });
			}
			def.Init();
			DevCreated(def, group);
			return def;
		}

		// 16-bit mono PCM with the plain 44-byte header.
		private static AudioClip ReadWav(string path, string name)
		{
			byte[] data = File.ReadAllBytes(path);
			int rate = BitConverter.ToInt32(data, 24);
			float[] samples = new float[(data.Length - 44) / 2];
			for (int i = 0; i < samples.Length; i++)
			{
				samples[i] = BitConverter.ToInt16(data, 44 + i * 2) / 32768f;
			}
			AudioClip clip = RifleAssets.Keep(AudioClip.Create(name, samples.Length, 1, rate, false));
			if (!AudioClip.SetData(clip, (Il2CppStructArray<float>)samples, samples.Length, 0))
			{
				Mod.Log.Warning("Could not load " + path);
			}
			return clip;
		}

		static partial void DevCreated(SoundDef def, string group);
	}
}
