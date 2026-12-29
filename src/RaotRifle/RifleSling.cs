// this mod is made by EfendiRe
using AoTGameEngine.Character;
using UnityEngine;

namespace RaotRifle
{
	// Two meshes: one skinned to the body for the back, one hanging under the rifle for the hands.
	internal sealed class RifleSling
	{
		private const float OFF_BACK = 0.1f;

		private readonly Transform rifle;

		private readonly SkinnedMeshRenderer worn;

		private readonly MeshRenderer hanging;

		public RifleSling(CharacterObject owner, Transform rifle, Transform chest, Material[] materials)
		{
			this.rifle = rifle;
			hanging = RifleAssets.AddMesh("RifleSlingHanging", rifle, RifleAssets.HangingSlingMesh, materials).GetComponent<MeshRenderer>();
			worn = new GameObject("RifleSlingWorn").AddComponent<SkinnedMeshRenderer>();
			worn.transform.SetParent(rifle, false);
			worn.sharedMesh = RifleAssets.WornSlingMesh;
			worn.sharedMaterials = materials;
			Transform rightShoulder = CharacterUtils.Bones.GetBone(owner.RigRootTransform, CharacterBone.RightUpperArm).parent;
			worn.bones = new[] { chest, chest.parent, chest.parent.parent, rightShoulder };
			worn.rootBone = chest;
			worn.localBounds = new Bounds(Vector3.zero, Vector3.one * 2f);
			int fit = RifleAssets.WornSlingMesh.GetBlendShapeIndex(owner.CharDef.Character.ToString());
			if (fit >= 0)
			{
				worn.SetBlendShapeWeight(fit, 100f);
			}
		}

		public void Tick(Vector3 slungPosition)
		{
			worn.enabled = Vector3.Distance(rifle.localPosition, slungPosition) < OFF_BACK;
			hanging.enabled = !worn.enabled;
		}
	}
}
