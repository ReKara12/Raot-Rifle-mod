// this mod is made by EfendiRe
using System.Collections;
using AoTGameEngine.Input;
using AoTNetworking.Clients;
using AoTNetworking;
using AoTNetworking.Game.Projectiles;
using AoTNetworking.Modules;
using HarmonyLib;
using MelonLoader;
using Player.Managers.Combat;
using UnityEngine;

namespace RaotRifle
{
	internal static class RifleShot
	{
		private static SpearProjectile myBullet;

		public static void Begin(ApgGunShotBaseAttack attack, float charge)
		{
			myBullet = null;
			MelonCoroutines.Start(Run(attack, charge));
		}

		public static void OnBulletSpawned(SpearProjectile bullet)
		{
			if (bullet.ownerId == MirrorNetworkHub.MyClientId)
			{
				myBullet = bullet;
			}
		}

		private static IEnumerator Run(ApgGunShotBaseAttack attack, float charge)
		{
			// Same minimum delay as the Thunder Spear.
			float ping = MirrorNetworkHub.IsOnline ? MirrorNetworkHub.MyClientObject.SyncPing / 1000f : 0f;
			float requestAt = Time.realtimeSinceStartup + Mathf.Max(0f, RifleTuning.TriggerDelay - ping);
			while (Time.realtimeSinceStartup < requestAt)
			{
				yield return null;
			}
			if (attack.IsActive && MirrorNetworkHub.IsOnline)
			{
				AoTNetworkModule.GetInstance<MirrorProjectileModule>().RequestProjectile(ProjectileType.ThunderSpear, charge, Button.LeftAction, false);
				float deadline = Time.realtimeSinceStartup + RifleTuning.ServerTimeout;
				while (myBullet == null && Time.realtimeSinceStartup < deadline)
				{
					yield return null;
				}
				while (myBullet != null)
				{
					yield return null;
				}
			}
			if (attack.IsActive)
			{
				attack.StopAttack();
			}
		}
	}

	[HarmonyPatch(typeof(ApgGunShotBaseAttack), nameof(ApgGunShotBaseAttack.StartShot))]
	internal static class Patch_StartShot
	{
		private static bool Prefix(ApgGunShotBaseAttack __instance, float chargePercent)
		{
			if (!Rifle.Is(__instance.main))
			{
				return true;
			}
			RifleShot.Begin(__instance, chargePercent);
			return false;
		}
	}

	[HarmonyPatch(typeof(SpearProjectile), nameof(SpearProjectile.SpawnEffects))]
	internal static class Patch_SpawnEffects
	{
		private static bool Prefix(SpearProjectile __instance)
		{
			if (!Rifle.Is(__instance.OwnerClient))
			{
				return true;
			}
			foreach (Renderer r in __instance.GetComponentsInChildren<Renderer>(true))
			{
				r.enabled = false;
			}
			RifleShot.OnBulletSpawned(__instance);
			MirrorClientObject shooter = __instance.OwnerClient;
			Ray bullet = new Ray(__instance.transform.position, __instance.transform.forward);
			RifleRig rig = shooter.Player.IsActive ? RifleRig.Of(Rifle.CharacterOf(shooter)) : null;
			if (rig != null)
			{
				rig.ShowShot(shooter, bullet);
			}
			else
			{
				RifleVisuals.PlayShot(shooter, bullet);
			}
			return false;
		}
	}
}
