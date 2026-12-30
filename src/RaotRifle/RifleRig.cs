// this mod is made by EfendiRe
using System;
using AoTGameEngine.Character;
using Player.DataContainers;
using Player.HoldableItems;
using UnhollowerBaseLib.Attributes;
using AoTNetworking.Clients;
using UnityEngine;

namespace RaotRifle
{
	public partial class RifleRig : MonoBehaviour
	{
		public RifleRig(IntPtr ptr)
			: base(ptr)
		{
		}

		private class Part
		{
			public Transform Transform;

			public Vector3 SlungPosition;

			public Quaternion SlungRotation;

			public Vector3 DefaultPosition;

			public Quaternion DefaultRotation;

			public bool HasDefault;
		}

		private CharacterObject character;

		private HoldableItem item;

		private Transform chest;

		private Transform rightHand;

		private Transform rightThigh;

		private Transform model;

		private Transform muzzle;

		private Vector3 muzzleOnBody;

		private bool muzzleKnown;

		private MirrorClientObject shooter;

		private Ray shot;

		private Transform bolt;

		private Transform enBloc;

		private Part[] parts;

		private Renderer[] enBlocRenderers;

		private Transform clipHolder;

		private GameObject[] spareClips;

		private RifleAnimator animator;

		private RifleLook look;

		private RifleGlint glint;

		private RifleSling sling;

		private bool wasInReload;

		private bool held;

		private Vector3 positionInHand;

		private Quaternion rotationInHand;

		private bool ragdolling;

		private Transform fallenRifle;

		public bool Reloading { get; private set; }

		public bool Aiming => animator != null && animator.Aiming;

		public bool ReadyToFire => animator == null || animator.ReadyToFire;

		// Shots arrive between the animator and LateUpdate, when the rifle is not turned to the camera yet.
		public Vector3 MuzzlePosition => muzzleKnown ? character.transform.TransformPoint(muzzleOnBody) : base.transform.position;

		private bool Loaded => Mathf.Max(item.CurrentDurability.L, item.CurrentDurability.R) > 0;

		[HideFromIl2Cpp]
		public static RifleRig Of(HoldableItem item)
		{
			return (item == null) ? null : item.GetComponent<RifleRig>();
		}

		[HideFromIl2Cpp]
		public static RifleRig Of(CharacterObject character)
		{
			return (character == null) ? null : Of(character.EquippedItem);
		}

		[HideFromIl2Cpp]
		public void Init(CharacterObject owner, HoldableItem holdable, Material template)
		{
			character = owner;
			item = holdable;
			Transform root = owner.RigRootTransform;
			chest = CharacterUtils.Bones.GetBone(root, CharacterBone.Chest);
			rightHand = CharacterUtils.Bones.GetBone(root, CharacterBone.RightHand);
			rightThigh = CharacterUtils.Bones.GetBone(root, CharacterBone.RightUpperLeg);
			Material[] materials = RifleAssets.RifleMaterials(template);
			BuildModel(materials, template);
			AddSpareClips();
			look = new RifleLook(owner, model);
			glint = new RifleGlint(owner);
			sling = new RifleSling(owner, model, chest, materials);
			RifleSounds.Prepare();
			DevInit();
			animator = new RifleAnimator(owner);
		}

		// The clips find these objects by name.
		[HideFromIl2Cpp]
		private void BuildModel(Material[] materials, Material template)
		{
			model = new GameObject("RifleModel").transform;
			model.SetParent(chest, false);
			RifleAssets.AddMesh("Body", model, RifleAssets.BodyMesh, materials);
			bolt = new GameObject("BoltHandle").transform;
			bolt.SetParent(model, false);
			RifleAssets.AddMesh("BoltMesh", bolt, RifleAssets.BoltMesh, materials);
			muzzle = new GameObject("Muzzle").transform;
			muzzle.SetParent(model, false);
			muzzle.localPosition = RifleTuning.MuzzlePoint;
			enBloc = RifleAssets.AddMesh("EnBloc", model, RifleAssets.EnBlocMesh, RifleAssets.SteelMaterial(template));
			Transform rounds = RifleAssets.AddMesh("EnBlocRounds", enBloc, RifleAssets.RoundsMesh, RifleAssets.BrassMaterial(template), RifleAssets.CopperMaterial(template));
			enBlocRenderers = new Renderer[] { enBloc.GetComponent<MeshRenderer>(), rounds.GetComponent<MeshRenderer>() };
			parts = new[]
			{
				Slung(model, RifleTuning.BackPosition, Quaternion.Euler(RifleTuning.BackRotation)),
				Slung(bolt, RifleTuning.BoltPivot, Quaternion.identity),
				Slung(enBloc, RifleTuning.LoadedClipPosition, Quaternion.identity),
				Slung(rounds, Vector3.zero, Quaternion.identity)
			};
		}

		[HideFromIl2Cpp]
		private static Part Slung(Transform t, Vector3 position, Quaternion rotation)
		{
			t.localPosition = position;
			t.localRotation = rotation;
			return new Part { Transform = t, SlungPosition = position, SlungRotation = rotation };
		}

		[HideFromIl2Cpp]
		private void AddSpareClips()
		{
			clipHolder = new GameObject("RifleClips").transform;
			clipHolder.SetParent(rightThigh, false);
			spareClips = new GameObject[RifleTuning.SpareRounds];
			for (int i = 0; i < spareClips.Length; i++)
			{
				Transform clip = RifleAssets.AddMesh("clip_" + i, clipHolder, RifleAssets.EnBlocMesh, enBlocRenderers[0].sharedMaterial);
				RifleAssets.AddMesh("rounds", clip, RifleAssets.RoundsMesh, enBlocRenderers[1].sharedMaterials);
				spareClips[i] = clip.gameObject;
			}
			PlaceSpareClips();
		}

		[HideFromIl2Cpp]
		private void PlaceSpareClips()
		{
			clipHolder.localPosition = RifleTuning.SpareClipPosition;
			clipHolder.localRotation = Quaternion.Euler(RifleTuning.SpareClipRotation);
			for (int i = 0; i < spareClips.Length; i++)
			{
				spareClips[i].transform.localPosition = Vector3.left * (i * RifleTuning.SpareClipSpacing);
			}
		}

		[HideFromIl2Cpp]
		public void Cleanup()
		{
			try
			{
				if (clipHolder != null)
				{
					UnityEngine.Object.Destroy(clipHolder.gameObject);
				}
				glint?.Destroy();
				RemoveFallenRifle();
				if (model != null)
				{
					UnityEngine.Object.Destroy(model.gameObject);
				}
			}
			catch (Exception e)
			{
				Mod.Log.Warning("Rifle cleanup: " + e.Message);
			}
			DevCleanup();
			spareClips = null;
			glint = null;
			sling = null;
			model = null;
		}

		[HideFromIl2Cpp]
		public void DriveAnimator(PlayerStateData state, bool doubleHooked)
		{
			animator?.Drive(state, doubleHooked);
		}

		// A dash can cut the reload animation before it loads the round.
		[HideFromIl2Cpp]
		public void UpdateReload(bool reloading)
		{
			bool finished = Reloading && !reloading;
			Reloading = reloading;
			if (finished && !item.HasLeftDurability)
			{
				item.Reload(true, true);
			}
		}

		// Shown after this frame's pose, so the flash starts at the muzzle.
		[HideFromIl2Cpp]
		public void ShowShot(MirrorClientObject client, Ray bullet)
		{
			shooter = client;
			shot = bullet;
		}

		[HideFromIl2Cpp]
		public void OnShot()
		{
			animator?.OnShot();
			bool drop = model != null;
			DevKeepClip(ref drop);
			if (drop)
			{
				DropEmptyClip();
			}
		}

		[HideFromIl2Cpp]
		private void DropEmptyClip()
		{
			Transform clip = RifleAssets.AddMesh("RifleEmptyClip", null, RifleAssets.EnBlocMesh, enBlocRenderers[0].sharedMaterial);
			clip.SetPositionAndRotation(enBloc.position + model.up * RifleTuning.ClipStartHeight, model.rotation);
			Rigidbody body = clip.gameObject.AddComponent<Rigidbody>();
			body.mass = RifleTuning.ClipMass;
			body.velocity = character.Data.PhysicsCache.Velocity + model.up * RifleTuning.ClipSpeedUp + model.right * RifleTuning.ClipSpeedRight - model.forward * RifleTuning.ClipSpeedBack;
			body.angularVelocity = model.right * RifleTuning.ClipTumble + model.forward * RifleTuning.ClipRoll;
			UnityEngine.Object.Destroy(clip.gameObject, RifleTuning.ClipLifetime);
		}

		private void LateUpdate()
		{
			if (character == null || model == null || chest == null || animator == null)
			{
				return;
			}
			SetRagdolling(character.Ragdoll != null && character.Ragdoll.IsRagdolling);
			if (ragdolling)
			{
				model.localPosition = parts[0].SlungPosition;
				model.localRotation = parts[0].SlungRotation;
			}
			else
			{
				PlaceSlung();
				DevPose();
				look.Follow(animator.ShowsReady, animator.ShowsAim);
				muzzleOnBody = character.transform.InverseTransformPoint(muzzle.position);
				muzzleKnown = true;
				RememberHand();
				UpdateAction();
				UpdateSpareClips();
				PlayReloadSound();
				glint?.Tick(MuzzlePosition);
			}
			if (shooter != null)
			{
				RifleVisuals.PlayShot(shooter, shot);
				shooter = null;
			}
			sling?.Tick(parts[0].SlungPosition);
		}

		[HideFromIl2Cpp]
		private void RememberHand()
		{
			held = animator.HeldWeight() > 0.5f;
			if (held)
			{
				positionInHand = rightHand.InverseTransformPoint(model.position);
				rotationInHand = Quaternion.Inverse(rightHand.rotation) * model.rotation;
			}
		}

		// Physics moves the bones after this script, so a copy hangs on the hand. The clips need the real one below the chest.
		[HideFromIl2Cpp]
		private void SetRagdolling(bool now)
		{
			if (now == ragdolling)
			{
				return;
			}
			ragdolling = now;
			glint?.Hide();
			if (now && held)
			{
				fallenRifle = UnityEngine.Object.Instantiate(model, rightHand);
				fallenRifle.localPosition = positionInHand;
				fallenRifle.localRotation = rotationInHand;
				model.gameObject.SetActive(false);
			}
			else if (!now)
			{
				RemoveFallenRifle();
				model.gameObject.SetActive(true);
			}
		}

		[HideFromIl2Cpp]
		private void RemoveFallenRifle()
		{
			if (fallenRifle != null)
			{
				UnityEngine.Object.Destroy(fallenRifle.gameObject);
			}
		}

		// Clips without the rifle reset it to its default place.
		[HideFromIl2Cpp]
		private void PlaceSlung()
		{
			float slung = 1f - animator.HeldWeight();
			if (slung <= 0.001f)
			{
				return;
			}
			foreach (Part part in parts)
			{
				Transform t = part.Transform;
				if (slung >= 0.999f)
				{
					part.DefaultPosition = t.localPosition;
					part.DefaultRotation = t.localRotation;
					part.HasDefault = true;
					t.localPosition = part.SlungPosition;
					t.localRotation = part.SlungRotation;
					t.localScale = Vector3.one;
				}
				else if (part.HasDefault)
				{
					t.localPosition += slung * (part.SlungPosition - part.DefaultPosition);
					t.localRotation = Quaternion.Slerp(Quaternion.identity, part.SlungRotation * Quaternion.Inverse(part.DefaultRotation), slung) * t.localRotation;
				}
			}
		}

		[HideFromIl2Cpp]
		private void UpdateAction()
		{
			bool empty = !Loaded && !animator.Reloading && !animator.AwaitingServer;
			foreach (Renderer r in enBlocRenderers)
			{
				r.enabled = !empty;
			}
			if (empty && !animator.BoltMoves)
			{
				bolt.localPosition = RifleTuning.BoltOpenPosition;
				bolt.localRotation = Quaternion.Euler(0f, 0f, RifleTuning.BoltOpenAngle);
			}
		}

		[HideFromIl2Cpp]
		private void UpdateSpareClips()
		{
			int spare = Mathf.Max(item.RemainingAmmo.L, item.RemainingAmmo.R);
			for (int i = 0; i < spareClips.Length; i++)
			{
				spareClips[i].SetActive(i < spare);
			}
		}

		[HideFromIl2Cpp]
		private void PlayReloadSound()
		{
			bool reloading = animator.Reloading;
			if (reloading && !wasInReload)
			{
				RifleSounds.PlayReload(character.transform);
			}
			wasInReload = reloading;
		}

		[HideFromIl2Cpp]
		partial void DevInit();

		[HideFromIl2Cpp]
		partial void DevPose();

		[HideFromIl2Cpp]
		partial void DevCleanup();

		[HideFromIl2Cpp]
		partial void DevKeepClip(ref bool drop);
	}
}
