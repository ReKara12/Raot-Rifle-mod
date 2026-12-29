// this mod is made by EfendiRe
using System.Collections.Generic;
using AoTGameData;
using AoTGameEngine.Character;
using AoTGameEngine.CustomTypes;
using AoTNetworking.Clients;
using Player;
using Player.DataContainers;
using Player.HUD;
using Player.HoldableItems;
using UnhollowerBaseLib;
using UnityEngine;

namespace RaotRifle
{
	internal static class Rifle
	{
		public static readonly WeaponType Weapon = (WeaponType)RifleTuning.WeaponId;

		public static bool Is(WeaponType type)
		{
			return (int)type == RifleTuning.WeaponId;
		}

		public static bool Is(CharacterObject character)
		{
			return character != null && Is(character.EquippedGear);
		}

		public static bool Is(PlayerMain main)
		{
			return main != null && main.Data != null && Is(main.Character);
		}

		public static bool Is(MirrorClientObject client)
		{
			return client != null && Is(client.SyncWeapon);
		}

		public static bool IsMine(CharacterObject character)
		{
			PlayerMain main = PlayerMain.Instance;
			return main != null && main.Data != null && character != null && main.Character != null && main.Character.Pointer == character.Pointer;
		}

		public static bool InHands(PlayerStateData state)
		{
			return state.AttackPhase == AttackPhase.Poise || state.AttackPhase == AttackPhase.Release;
		}

		public static CharacterObject CharacterOf(MirrorClientObject client)
		{
			return client.Player.NWP.DataManager.Data.Character;
		}
	}

	internal static partial class RifleDefs
	{
		private static GearDef gear;

		private static AttackDef attack;

		public static GearDef Gear
		{
			get
			{
				if (gear == null)
				{
					GearDef sword = DataDefManager.GetGearDef(WeaponType.Sword);
					gear = RifleAssets.Keep(Object.Instantiate(DataDefManager.GetGearDef(WeaponType.Spear)));
					gear.name = "Rifle";
					gear.Type = Rifle.Weapon;
					gear.Name = "Rifles";
					gear.animatorOverride = RifleAnim.CreateControllers(sword.animatorOverride);
					gear.selectMenuAnimatorOverride = sword.selectMenuAnimatorOverride;
					gear.gasExhaustData = sword.gasExhaustData;
					gear.leftHookData = sword.leftHookData;
					gear.rightHookData = sword.rightHookData;
					gear.portrait = RifleAssets.Portrait;
					DevCreated(gear);
					ApplyTuning();
				}
				return gear;
			}
		}

		public static AttackDef Attack
		{
			get
			{
				if (attack == null)
				{
					AttackDef ts = DataDefManager.GetAttackDef(AttackType.ThunderSpear);
					attack = RifleAssets.Keep(Object.Instantiate(DataDefManager.GetAttackDef(AttackType.ApgGun)));
					attack.name = "RifleAttack";
					attack.AttackZoomStrength = 1f;
					attack.AllowDualAttack = true;
					attack.AllowStaggeredDualAttack = false;
					attack.InitialGasCostMultiplier = ts.InitialGasCostMultiplier;
					attack.InitialStressCostMultiplier = ts.InitialStressCostMultiplier;
					attack.HasFullChargeStressMultiplier = ts.HasFullChargeStressMultiplier;
					attack.FullChargeStressMultiplier = ts.FullChargeStressMultiplier;
					attack.HasMissedAttackPenalty = ts.HasMissedAttackPenalty;
					attack.MissedAttackStressPenalty = ts.MissedAttackStressPenalty;
					attack.MissedAttackStressThreshold = ts.MissedAttackStressThreshold;
					attack.AllowAttackWhileStressed = ts.AllowAttackWhileStressed;
					attack.AttackCooldownTime = ts.AttackCooldownTime;
					attack.HasChargeRestrictions = true;
					attack.RequiresNoHooks = false;
					attack.RequiresNoSameSideHook = false;
					attack.RequiresNonActiveOther = false;
					DevCreated(attack);
					ApplyTuning();
				}
				return attack;
			}
		}

		public static void ApplyTuning()
		{
			if (gear != null)
			{
				gear.reloadDurationSingle = RifleTuning.ReloadSeconds;
				gear.reloadDurationDouble = RifleTuning.ReloadSeconds;
			}
			if (attack != null)
			{
				Range2 charge = attack.AttackChargeTime;
				charge.min = Mathf.Min(RifleTuning.ChargeMin, RifleTuning.ChargeMax);
				charge.max = RifleTuning.ChargeMax;
				attack.AttackChargeTime = charge;
			}
		}

		// Implemented in the dev build only.
		static partial void DevCreated(GearDef def);

		static partial void DevCreated(AttackDef def);
	}

	internal static class RifleItemSetup
	{
		public static void Apply(CharacterObject character, Vector2 ammo)
		{
			HoldableItem item = character.EquippedItem;
			if (item == null)
			{
				return;
			}
			Material template = HideApgModel(item);
			if (template == null)
			{
				Mod.Log.Warning("APG material not found; the rifle uses a default material");
			}
			ApgGunItem gun = item.TryCast<ApgGunItem>();
			if (gun != null)
			{
				gun.leftCannisters = new Il2CppReferenceArray<MeshRenderer>(0);
				gun.rightCannisters = new Il2CppReferenceArray<MeshRenderer>(0);
			}
			HideApgAmmo(character);
			item.hasSharedAmmoAndDurability = true;
			item.maxAmmo = RifleTuning.SpareRounds;
			int spare = Mathf.Clamp(Mathf.RoundToInt(RifleTuning.SpareRounds * Mathf.Max(ammo.x, ammo.y)), (ammo.x > 0f || ammo.y > 0f) ? 1 : 0, RifleTuning.SpareRounds);
			item.SetAmmo(spare, spare);
			int loaded = Mathf.Max(item.CurrentDurability.L, item.CurrentDurability.R);
			item.SetDurability(loaded, loaded);
			foreach (EquipmentStatusHUD hud in HudsOf(character))
			{
				hud.OnItemChanged(null, item);
			}
			item.gameObject.AddComponent<RifleRig>().Init(character, item, template);
		}

		private static Material HideApgModel(HoldableItem item)
		{
			List<Renderer> renderers = new List<Renderer>();
			foreach (Transform part in new[] { item.itemData.left.itemTransform, item.itemData.right.itemTransform, item.transform })
			{
				if (part != null)
				{
					renderers.AddRange(part.GetComponentsInChildren<Renderer>(true));
					foreach (LODGroup lod in part.GetComponentsInChildren<LODGroup>(true))
					{
						lod.enabled = false;
					}
				}
			}
			Material template = null;
			foreach (Renderer r in renderers)
			{
				// TryCast is unreliable here.
				string typeName = r.GetIl2CppType().Name;
				if (typeName == "TrailRenderer")
				{
					r.Cast<TrailRenderer>().widthMultiplier = 0f;
					continue;
				}
				if (template == null && typeName == "MeshRenderer" && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainColor"))
				{
					template = r.sharedMaterial;
				}
				r.enabled = false;
				r.forceRenderingOff = true;
			}
			return template;
		}

		private static void HideApgAmmo(CharacterObject character)
		{
			foreach (HoldableItemAmmo ammo in character.GetComponentsInChildren<HoldableItemAmmo>(true))
			{
				foreach (Renderer r in ammo.GetComponentsInChildren<Renderer>(true))
				{
					r.enabled = false;
				}
			}
		}

		public static EquipmentStatusHUD[] HudsOf(CharacterObject character)
		{
			return Rifle.IsMine(character) ? Object.FindObjectsOfType<EquipmentStatusHUD>() : new EquipmentStatusHUD[0];
		}
	}
}
