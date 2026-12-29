// this mod is made by EfendiRe
using System;
using AoTGameData;
using AoTGameEngine.Character;
using HarmonyLib;
using Player.Controllers;
using Player.DataContainers;
using Player.HoldableItems;
using UnityEngine;

namespace RaotRifle
{
	[HarmonyPatch(typeof(DataDefManager), nameof(DataDefManager.GetGearDef))]
	internal static class Patch_GetGearDef
	{
		private static bool Prefix(WeaponType type, ref GearDef __result)
		{
			if (!Rifle.Is(type))
			{
				return true;
			}
			__result = RifleDefs.Gear;
			return false;
		}
	}

	[HarmonyPatch(typeof(CharacterObject), nameof(CharacterObject.AssignWeapon))]
	internal static class Patch_AssignWeapon
	{
		private static bool Prefix(CharacterObject __instance, WeaponType type, Vector2 durability, Vector2 ammo)
		{
			if (!Rifle.Is(type))
			{
				return true;
			}
			try
			{
				__instance.AssignWeapon(WeaponType.Gun, durability, ammo);
				RifleItemSetup.Apply(__instance, ammo);
			}
			catch (Exception e)
			{
				Mod.Log.Error("Could not set up the rifle item: " + e);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(CharacterObject), nameof(CharacterObject.MeshVisible), MethodType.Setter)]
	internal static class Patch_MeshVisible
	{
		private static void Postfix(CharacterObject __instance, bool value)
		{
			if (!Rifle.Is(__instance))
			{
				return;
			}
			foreach (SkinnedMeshRenderer r in __instance.odmMeshRenderers)
			{
				r.gameObject.SetActive(value);
			}
			foreach (SkinnedMeshRenderer r in __instance.apgMeshRenderers)
			{
				r.gameObject.SetActive(false);
			}
		}
	}

	[HarmonyPatch(typeof(PlayerAnimationControllerBase), nameof(PlayerAnimationControllerBase.SetAttacking))]
	internal static class Patch_SetAttacking
	{
		private static void Postfix(PlayerAnimationControllerBase __instance)
		{
			if (__instance.Data == null || !Rifle.Is(__instance.Data.Character))
			{
				return;
			}
			RifleRig rig = RifleRig.Of(__instance.Data.Character);
			if (rig == null)
			{
				return;
			}
			PlayerStateData state = __instance.Data.StateData;
			rig.DriveAnimator(state, __instance.Data.GearData.IsDoubleHooked);
			if (state.TryCast<LocalPlayerState>() != null)
			{
				rig.UpdateReload(state.IsReloading);
			}
		}
	}

	// An interrupted reload restarts and must not unload the rifle again.
	[HarmonyPatch(typeof(HoldableItem), nameof(HoldableItem.Empty))]
	internal static class Patch_ItemEmpty
	{
		private static bool Prefix(HoldableItem __instance)
		{
			RifleRig rig = RifleRig.Of(__instance);
			return rig == null || rig.Reloading;
		}
	}

	// The animation event and UpdateReload may both load the round.
	[HarmonyPatch(typeof(HoldableItem), nameof(HoldableItem.Reload))]
	internal static class Patch_ItemReload
	{
		private static bool Prefix(HoldableItem __instance)
		{
			RifleRig rig = RifleRig.Of(__instance);
			return rig == null || !__instance.HasLeftDurability;
		}
	}

	// The spear's reload state would drop APG canisters.
	[HarmonyPatch(typeof(HoldableItem), nameof(HoldableItem.SpawnEjectedMesh))]
	internal static class Patch_SpawnEjectedMesh
	{
		private static bool Prefix(HoldableItem __instance)
		{
			return RifleRig.Of(__instance) == null;
		}
	}

	[HarmonyPatch(typeof(HoldableItem), nameof(HoldableItem.DestroyItem))]
	internal static class Patch_DestroyItem
	{
		private static void Prefix(HoldableItem __instance)
		{
			RifleRig rig = RifleRig.Of(__instance);
			if (rig != null)
			{
				rig.Cleanup();
			}
		}
	}
}
