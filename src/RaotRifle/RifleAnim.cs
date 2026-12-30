// this mod is made by EfendiRe
using System.Collections.Generic;
using UnityEngine;

namespace RaotRifle
{
	// "@" entries only apply while the rifle is in the hands.
	internal static class RifleAnim
	{
		private static readonly Dictionary<string, AnimationClip> baseClips = new Dictionary<string, AnimationClip>();

		private static readonly Dictionary<string, AnimationClip> inHandClips = new Dictionary<string, AnimationClip>();

		public static AnimatorOverrideController SlungController { get; private set; }

		public static AnimatorOverrideController InHandController { get; private set; }

		public static void Load()
		{
			Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
			foreach (string line in RifleAssets.FromBundle<TextAsset>("rifle_overrides").text.Split('\n'))
			{
				string[] pair = line.Trim().Split('=');
				if (pair.Length != 2)
				{
					continue;
				}
				if (!clips.TryGetValue(pair[1], out AnimationClip clip))
				{
					clip = RifleAssets.FromBundle<AnimationClip>(pair[1]);
					clips[pair[1]] = clip;
				}
				if (pair[0][0] == '@')
				{
					inHandClips[pair[0].Substring(1)] = clip;
				}
				else
				{
					baseClips[pair[0]] = clip;
				}
			}
			Mod.Log.Msg($"Rifle clips: {baseClips.Count} base, {inHandClips.Count} in hand");
		}

		public static AnimatorOverrideController CreateControllers(AnimatorOverrideController source)
		{
			SlungController = Build(source, "rifle_slung", baseClips);
			InHandController = Build(SlungController, "rifle_in_hand", inHandClips);
			return SlungController;
		}

		private static AnimatorOverrideController Build(AnimatorOverrideController source, string name, Dictionary<string, AnimationClip> clips)
		{
			AnimatorOverrideController controller = RifleAssets.Keep(UnityEngine.Object.Instantiate(source));
			controller.name = name;
			foreach (KeyValuePair<string, AnimationClip> pair in clips)
			{
#if LINUX
				controller[pair.Key] = pair.Value;
#else
				controller.set_Item(pair.Key, pair.Value);
#endif
			}
			return controller;
		}
	}
}
