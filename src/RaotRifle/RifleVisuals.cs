// this mod is made by EfendiRe
using System;
using AoTGameData;
using AoTGameEngine;
using AoTGameEngine.Character;
using AoTGameEngine.Effects;
using AoTGameEngine.Utils;
using AoTNetworking;
using AoTNetworking.Clients;
using UnhollowerBaseLib.Attributes;
using UnityEngine;

namespace RaotRifle
{
	internal static class RifleVisuals
	{
		private static Camera viewer;

		private static float viewerSearchTime = -10f;

		public static Ray GetShotRay(CharacterObject character)
		{
			RifleRig rig = RifleRig.Of(character);
			Vector3 origin = (rig != null) ? rig.MuzzlePosition : character.transform.position + Vector3.up * RifleTuning.BackupMuzzleHeight;
			origin += character.Data.PhysicsCache.Velocity * (Time.fixedDeltaTime * RifleTuning.MuzzleLead);
			Vector3 direction = character.Data.GetCameraLookAtDirection(origin);
			Vector3 body = new Vector3(character.Data.Transform.position.x, origin.y, character.Data.Transform.position.z);
			if (Physics.Linecast(body, origin, LayerUtils.BulletBlocker))
			{
				origin = body;
			}
			return new Ray(origin, direction);
		}

		// Without the APG's own shot sound.
		private static VisualEffectObject PlayFlash(Ray shot)
		{
			EffectDef def = DataDefManager.GetEffectDef(EffectType.GunShotSingle);
			bool sound = def.HasSound;
			def.HasSound = false;
			try
			{
				return MonoSingleton<EffectPlayer>.Instance.PlayEffect(def, shot.origin, Quaternion.LookRotation(shot.direction), null, false, -1);
			}
			finally
			{
				def.HasSound = sound;
			}
		}

		public static void PlayShot(MirrorClientObject shooter, Ray bullet)
		{
			Color color = MirrorGameModeUtils.GetPlayerOrTeamColor(shooter, MirrorGameModeUtils.ColorEffect.Theme);
			CharacterObject character = shooter.Player.IsActive ? Rifle.CharacterOf(shooter) : null;
			RifleRig rig = RifleRig.Of(character);
			Vector3 origin = (rig != null) ? rig.MuzzlePosition : bullet.origin;
			bool blocked = Physics.Raycast(bullet, out RaycastHit hit, RifleTuning.Range, LayerUtils.BulletBlocker, QueryTriggerInteraction.Ignore);
			Vector3 path = (blocked ? hit.point : bullet.GetPoint(RifleTuning.Range)) - origin;
			float length = path.magnitude;
			Ray shotRay = new Ray(origin, (length > 1f) ? path : bullet.direction);
			VisualEffectObject effect = PlayFlash(shotRay);
			Material tracerMaterial = null;
			if (effect != null)
			{
				foreach (ParticleSystem system in effect.GetComponentsInChildren<ParticleSystem>())
				{
					string n = system.name;
					if (n == "spread" || n == "muzzle_flash")
					{
						if (n == "spread")
						{
							tracerMaterial = system.GetComponent<ParticleSystemRenderer>().sharedMaterial;
						}
						if (!(n == "spread" ? RifleTuning.ShowPellets : RifleTuning.ShowMuzzleFlash))
						{
							system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
						}
					}
				}
			}
			RifleTracer.Spawn(shotRay, length, RifleTuning.BulletSpeed, color, tracerMaterial);
			RifleSounds.PlayShot(shotRay.origin, (rig != null) ? character.transform : null);
			if (rig != null)
			{
				rig.OnShot();
			}
		}

		public static Camera FindCamera()
		{
			if (viewer != null && viewer.isActiveAndEnabled)
			{
				return viewer;
			}
			Camera main = Camera.main;
			if (main != null)
			{
				viewer = main;
				return main;
			}
			if (Time.unscaledTime - viewerSearchTime < 1f)
			{
				return null;
			}
			viewerSearchTime = Time.unscaledTime;
			Camera best = null;
			foreach (Camera c in Camera.allCameras)
			{
				if (c != null && c.isActiveAndEnabled && c.targetTexture == null && (best == null || c.depth > best.depth))
				{
					best = c;
				}
			}
			viewer = best;
			return best;
		}
	}

	public class RifleTracer : MonoBehaviour
	{
		public RifleTracer(IntPtr ptr)
			: base(ptr)
		{
		}

		private LineRenderer line;

		private Vector3 origin;

		private Vector3 direction;

		private float length;

		private float speed;

		private float startTime;

		[HideFromIl2Cpp]
		public static void Spawn(Ray ray, float length, float speed, Color color, Material material)
		{
			GameObject go = new GameObject("RifleTracer");
			RifleTracer tracer = go.AddComponent<RifleTracer>();
			LineRenderer line = go.AddComponent<LineRenderer>();
			line.positionCount = 2;
			line.useWorldSpace = true;
			line.startWidth = RifleTuning.TracerFrontWidth;
			line.endWidth = RifleTuning.TracerBackWidth;
			line.numCapVertices = 2;
			line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			line.receiveShadows = false;
			if (material != null)
			{
				line.sharedMaterial = material;
			}
			line.startColor = Color.Lerp(color, Color.white, RifleTuning.TracerWhite);
			line.endColor = new Color(color.r, color.g, color.b, 0f);
			tracer.line = line;
			tracer.origin = ray.origin;
			tracer.direction = ray.direction.normalized;
			tracer.length = Mathf.Max(0.5f, length);
			tracer.speed = Mathf.Max(1f, speed);
			tracer.startTime = Time.time;
			tracer.Step();
		}

		private void Update()
		{
			Step();
		}

		[HideFromIl2Cpp]
		private void Step()
		{
			float travelled = (Time.time - startTime) * speed;
			if (travelled - RifleTuning.TracerLength > length)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			line.SetPosition(0, origin + direction * Mathf.Min(travelled, length));
			line.SetPosition(1, origin + direction * Mathf.Clamp(travelled - RifleTuning.TracerLength, 0f, length));
		}
	}
}
