// this mod is made by EfendiRe
using System.IO;
using UnhollowerBaseLib;
using UnityEngine;

namespace RaotRifle
{
	internal static partial class RifleAssets
	{
		private const string BundleFile = "raotrifle_r7";

		private static Il2CppAssetBundle bundle;

		private static byte[] colorPng;

		private static byte[] portraitPng;

		private static byte[] killPng;

		private static byte[] parryPng;

		private static byte[] glintPng;

		private static Sprite portrait;

		private static Sprite killIcon;

		private static Sprite parryIcon;

		private static Sprite glint;

		private static Material[] rifleMaterials;

		private static Material brassMaterial;

		private static Material steelMaterial;

		private static Material copperMaterial;

		public static Mesh BodyMesh { get; private set; }

		public static Mesh BoltMesh { get; private set; }

		public static Mesh EnBlocMesh { get; private set; }

		public static Mesh RoundsMesh { get; private set; }

		public static Mesh WornSlingMesh { get; private set; }

		public static Mesh HangingSlingMesh { get; private set; }

		public static void Load(string dir)
		{
			string path = Path.Combine(dir, BundleFile);
			bundle = Il2CppAssetBundleManager.LoadFromFile(path);
			if (bundle == null)
			{
				throw new FileLoadException("Could not load " + path);
			}
			BodyMesh = FromBundle<Mesh>("rifle_body");
			BoltMesh = FromBundle<Mesh>("rifle_bolt");
			EnBlocMesh = FromBundle<Mesh>("rifle_enbloc");
			RoundsMesh = FromBundle<Mesh>("rifle_enbloc_rounds");
			WornSlingMesh = FromBundle<Mesh>("rifle_sling_worn");
			HangingSlingMesh = FromBundle<Mesh>("rifle_sling_hanging");
			DevSplitByColor(BodyMesh);
			DevSplitByColor(BoltMesh);
			DevSplitByColor(WornSlingMesh);
			DevSplitByColor(HangingSlingMesh);
			colorPng = File.ReadAllBytes(Path.Combine(dir, "rifle_color.png"));
			portraitPng = File.ReadAllBytes(Path.Combine(dir, "rifle_portrait.png"));
			killPng = File.ReadAllBytes(Path.Combine(dir, "rifle_kill.png"));
			parryPng = File.ReadAllBytes(Path.Combine(dir, "rifle_parry.png"));
			glintPng = File.ReadAllBytes(Path.Combine(dir, "rifle_glint.png"));
		}

		public static T FromBundle<T>(string name) where T : Object
		{
			T asset = bundle.LoadAsset<T>(name);
			if (asset == null)
			{
				throw new FileLoadException(BundleFile + " has no " + name);
			}
			return Keep(asset);
		}

		public static Sprite Portrait => portrait ?? (portrait = LoadSprite(portraitPng));

		public static Sprite KillIcon => killIcon ?? (killIcon = LoadSprite(killPng));

		public static Sprite ParryIcon => parryIcon ?? (parryIcon = LoadSprite(parryPng));

		public static Sprite Glint => glint ?? (glint = LoadSprite(glintPng));

		public static Transform AddMesh(string name, Transform parent, Mesh mesh, params Material[] materials)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.AddComponent<MeshFilter>().sharedMesh = mesh;
			go.AddComponent<MeshRenderer>().sharedMaterials = materials;
			return go.transform;
		}

		// Unity unloads unused assets on a map change.
		public static T Keep<T>(T asset) where T : Object
		{
			asset.hideFlags = HideFlags.DontUnloadUnusedAsset;
			return asset;
		}

		private static Texture2D LoadTexture(byte[] png)
		{
			Texture2D texture = Keep(new Texture2D(2, 2, TextureFormat.RGBA32, true));
			ImageConversion.LoadImage(texture, (Il2CppStructArray<byte>)png);
			return texture;
		}

		private static Sprite LoadSprite(byte[] png)
		{
			Texture2D texture = LoadTexture(png);
			return Keep(Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f));
		}

		public static Material[] RifleMaterials(Material template)
		{
			if (rifleMaterials == null && template != null)
			{
				rifleMaterials = new Material[BodyMesh.subMeshCount];
				Texture2D texture = LoadTexture(colorPng);
				for (int i = 0; i < rifleMaterials.Length; i++)
				{
					rifleMaterials[i] = Tint(template, "raot_rifle_" + i, Color.white);
					rifleMaterials[i].SetTexture("_Texture", texture);
				}
				DevCreated(rifleMaterials);
			}
			return rifleMaterials ?? new Material[1];
		}

		public static Material BrassMaterial(Material template)
		{
			return brassMaterial ?? (brassMaterial = Tint(template, "raot_rifle_brass", RifleTuning.BrassColor));
		}

		public static Material SteelMaterial(Material template)
		{
			return steelMaterial ?? (steelMaterial = Tint(template, "raot_rifle_steel", RifleTuning.ClipColor));
		}

		public static Material CopperMaterial(Material template)
		{
			return copperMaterial ?? (copperMaterial = Tint(template, "raot_rifle_copper", RifleTuning.CopperColor));
		}

		private static Material Tint(Material template, string name, Color color)
		{
			if (template == null)
			{
				return null;
			}
			Material material = Keep(new Material(template));
			material.name = name;
			foreach (string map in new[] { "_NormalMap", "_MaskSelfLit", "_MaskGloss", "_GlossTexture", "_ShadowColorTexture", "_ShadowTexture", "_MaskTexture" })
			{
				if (material.HasProperty(map))
				{
					material.SetTexture(map, null);
				}
			}
			material.DisableKeyword("_NORMALMAP");
			material.SetColor("_MainColor", color);
			if (color != Color.white)
			{
				// A black outline would hide the small parts.
				material.SetColor("_OutlineColor", color * 0.5f);
			}
			return material;
		}

		static partial void DevSplitByColor(Mesh mesh);

		static partial void DevCreated(Material[] materials);
	}
}
