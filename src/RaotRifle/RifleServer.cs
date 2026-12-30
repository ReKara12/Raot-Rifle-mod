// this mod is made by EfendiRe
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AoTGameEngine.Input;
using AoTGameEngine.Strikeables;
using AoTGameEngine.Utils;
using AoTNetworking;
using AoTNetworking.Clients;
using AoTNetworking.Game.Dummies;
using AoTNetworking.Game.Projectiles;
using AoTNetworking.Modules;
using AoTNetworking.Players;
using MelonLoader;
using Mirror;
using UnityEngine;

namespace RaotRifle
{
	internal static partial class RifleServer
	{
		private static readonly Dictionary<uint, float> lastShot = new Dictionary<uint, float>();

		public static bool HandleRequest(MirrorProjectileModule module, uint clientId, float charge)
		{
			if (!MirrorClientModule.TryGetClient(clientId, out MirrorClientObject client) || !Rifle.Is(client))
			{
				return false;
			}
			if (client.Player.IsActive && CooldownPassed(clientId))
			{
				Shoot(module, client, charge);
			}
			return true;
		}

		private static bool CooldownPassed(uint clientId)
		{
			float now = Time.time;
			if (lastShot.TryGetValue(clientId, out float previous) && now - previous < RifleTuning.ShortestShotInterval())
			{
				return false;
			}
			lastShot[clientId] = now;
			return true;
		}

		private static void Shoot(MirrorProjectileModule module, MirrorClientObject client, float charge)
		{
			Ray ray = RifleVisuals.GetShotRay(Rifle.CharacterOf(client));
			SpearProjectile bullet = UnityEngine.Object.Instantiate(module.GetPrefab(ProjectileType.ThunderSpear)).GetComponent<SpearProjectile>();
			bullet.InitializeServer(client.Id, charge, Button.LeftAction, false);
			bullet.transform.SetPositionAndRotation(ray.origin, Quaternion.LookRotation(ray.direction));
			module.projectiles.Add(bullet);
			NetworkServer.Spawn(bullet.gameObject, (NetworkConnection)null);
			// Stops the spear flight that spawning started.
			bullet.StopAllCoroutines();
			MelonCoroutines.Start(Fly(module, bullet, client, ray, charge));
		}

		private static IEnumerator Fly(MirrorProjectileModule module, SpearProjectile bullet, MirrorClientObject shooter, Ray ray, float charge)
		{
			float radius = RifleAccuracy.HitRadius(shooter.Player.LastValidVelocity.magnitude, charge);
			HashSet<IntPtr> struck = new HashSet<IntPtr>();
			float travelled = 0f;
			float lastStep = 0f;
			while (bullet != null && shooter != null && travelled < RifleTuning.Range)
			{
				float step = Mathf.Min(RifleTuning.BulletSpeed * Time.deltaTime, RifleTuning.Range - travelled + 0.001f);
				try
				{
					Sweep(bullet, shooter, ray, travelled - lastStep, lastStep + step, radius, struck);
				}
				catch (Exception e)
				{
					Mod.Log.Error("Rifle bullet: " + e);
					break;
				}
				lastStep = step;
				travelled += step;
				yield return null;
			}
			if (bullet != null)
			{
				module.projectiles.Remove(bullet);
				bullet.DestroyObject();
			}
		}

		private static void Sweep(SpearProjectile bullet, MirrorClientObject shooter, Ray ray, float from, float length, float radius, HashSet<IntPtr> struck)
		{
			var hits = StrikeableRegistry.Instance.RaycastAll(ray.GetPoint(from), ray.direction, length, bullet.OwnerStrikeable, null, -1f, AttackType.ApgGun, RaycastFlags.CheckInsideAndTeam | RaycastFlags.PingCompensationRewind);
			for (int i = 0; i < hits.Count; i++)
			{
				StrikeableHit hit = hits[i];
				StrikePoint point = hit.strikePoint;
				MirrorClientObject victim = VictimOf(point);
				// A player has several hit points; one bullet counts once.
				IntPtr body = (victim != null) ? victim.Pointer : point.Pointer;
				if (struck.Contains(body))
				{
					continue;
				}
				Vector3 target = (victim != null) ? MirrorNetworkHub.GetPingCompensatedPositionOfClient(victim, shooter, 0f) : point.Position;
				Vector3 offset = Vector3.ProjectOnPlane(ray.origin - target, ray.direction);
				if (victim != null && offset.magnitude > RifleAccuracy.HitRadiusAt(radius, Vector3.Distance(ray.origin, target)))
				{
					continue;
				}
				if (!RifleTuning.IgnoreWalls && !point.IsVisibleTight(ray.origin, offset.normalized, LayerUtils.BulletBlocker))
				{
					continue;
				}
				struck.Add(body);
				if (victim != null)
				{
					HitPlayer(shooter, victim);
				}
				else
				{
					HitTarget(shooter.Id, hit);
				}
			}
		}

		private static MirrorClientObject VictimOf(StrikePoint point)
		{
			MirrorNetworkedPlayer player = point.Owner.isPlayer ? point.Owner.GetComponentInParent<MirrorNetworkedPlayer>() : null;
			return (player != null) ? player.OwnerClient : null;
		}

		// ServerMakeAttackRequest would apply the team's APG permission.
		private static void HitPlayer(MirrorClientObject shooter, MirrorClientObject victim)
		{
			bool allowed = GameModeInfo.Settings.General.pvpEnabled;
			DevAllowHit(victim, ref allowed);
			if (!allowed || !victim.Player.IsActive || AoTNetworkModule.GetInstance<MirrorPlayerModule>().ClientHasSpawnProtection(victim))
			{
				return;
			}
			AoTNetworkModule.GetInstance<MirrorPvpModule>().requestManager.AddRequest(shooter.Id, victim.Id, AttackType.ApgGun, false);
		}

		private static void HitTarget(uint shooterId, StrikeableHit hit)
		{
			TrainingDummyCore dummy = hit.strikePoint.Owner.GetComponentInParent<TrainingDummyCore>();
			if (dummy != null)
			{
				HitDummy(dummy, shooterId, hit);
				return;
			}
			hit.strikePoint.Hit(hit, AttackType.ApgGun, false);
		}

		private static void HitDummy(TrainingDummyCore dummy, uint shooterId, StrikeableHit hit)
		{
			TrainingDummyHitHandler handler = dummy.hitHandler;
			if (handler == null)
			{
				return;
			}
			StrikePoint point = hit.strikePoint;
			int index = point.Index;
			bool special = false;
			if (handler.GetIl2CppType().Name == "TrainingDummyApgHitHandler")
			{
				var sets = new TrainingDummyApgHitHandler(handler.Pointer).TargetSets;
				var targets = (sets != null && sets.Length > 0) ? sets[0].Targets : null;
				if (targets == null || index < 0 || index >= targets.Length)
				{
					return;
				}
				TrainingDummyApgTarget target = targets[index];
				float angle = Vector3.Angle(target.targetDirectionTransform.forward, -hit.castedRay.direction);
				if (angle > 90f)
				{
					angle = 180f - angle;
				}
				float a = Mathf.Clamp01(angle / 90f);
				float radius = Mathf.Lerp(point.HitRadius * RifleTuning.DummyEdgeRadius, point.HitRadius, 1f - a * a);
				float planar = hit.GetPlanarDistance();
				if (planar > radius)
				{
					return;
				}
				special = target.Hits == 0 && radius * RifleTuning.DummyBullseye >= planar;
			}
			dummy.ServerReceiveHitRequest(shooterId, AttackType.ApgGun, special, index);
		}

		static partial void DevAllowHit(MirrorClientObject victim, ref bool allowed);
	}

	// The validator is inlined into this handler, and the message holds a bool Harmony marshals wrong.
	internal static unsafe class ProjectileRequestHook
	{
#if LINUX
		// Linux passes the 12 byte message in two registers, Windows passes its address.
		private struct Message
		{
			public long First;

			public int Second;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate void Handler(IntPtr module, IntPtr connection, Message message, IntPtr method);
#else
		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate void Handler(IntPtr module, IntPtr connection, MirrorProjectileModule.RequestProjectileMessage* message, IntPtr method);
#endif

		private static readonly Handler detour = OnRequest;

		private static Handler original;

		public static void Apply()
		{
			original = Il2CppRaw.Hook(typeof(MirrorProjectileModule), nameof(MirrorProjectileModule.HandleCreationRequest), detour);
		}

#if LINUX
		private static void OnRequest(IntPtr module, IntPtr connection, Message raw, IntPtr method)
		{
			var message = (MirrorProjectileModule.RequestProjectileMessage*)&raw;
#else
		private static void OnRequest(IntPtr module, IntPtr connection, MirrorProjectileModule.RequestProjectileMessage* message, IntPtr method)
		{
#endif
			try
			{
				if (message->type == ProjectileType.ThunderSpear && RifleServer.HandleRequest(new MirrorProjectileModule(module), new NetworkConnection(connection).identity.netId, message->charge))
				{
					return;
				}
			}
			catch (Exception e)
			{
				Mod.Log.Error("Rifle request: " + e);
			}
#if LINUX
			original(module, connection, raw, method);
#else
			original(module, connection, message, method);
#endif
		}
	}
}
