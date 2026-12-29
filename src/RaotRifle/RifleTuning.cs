// this mod is made by EfendiRe
using UnityEngine;

namespace RaotRifle
{
	internal static class RifleTuning
	{
		public const int WeaponId = 4;

		// Bullet
		public const float Range = 160f;
		public const float BulletSpeed = 180f;
		public const float HitRadiusStill = 1.2f;
		public const float HitRadiusFast = 0.6f;
		public const float PenaltySpeedMin = 5f;
		public const float PenaltySpeedMax = 25f;
		public const float NearDistance = 6f;
		public const float NearRadiusMultiplier = 0.6f;
		public const float MinChargeRadiusMultiplier = 0.7f;
		public const float DummyEdgeRadius = 1f / 6f;
		public const float DummyBullseye = 0.425f;

		// Aiming and shooting
		public const float ChargeMin = 0.125f;
		public const float ChargeMax = 0.275f;
		public const float FastAimTimeMultiplier = 1.4f;
		public const float TriggerDelay = 0.08f;
		public const float ServerTimeout = 1.5f;
		public const float AimZoomFovMultiplier = 0.45f;
		public const float ReelSpeedMultiplierWhileAiming = 0.7f;
		public const float MuzzleLead = 1f;
		public const float BackupMuzzleHeight = 1.4f;

		// Ammo
		public const int SpareRounds = 5;
		public const float ReloadSeconds = 1.7f;
		public const float ServerReloadShare = 0.75f;

		// Rules
		public static readonly bool IgnoreWalls = false;
		public static readonly bool AllowHooksInHand = false;
		public static readonly bool AllowHooksWhileReloading = false;
		public static readonly bool AllowDoubleHookedShot = false;
		public static readonly bool AllowAirReload = true;
		public static readonly bool AllowHookedReload = false;
		public static readonly bool AllowGasWhileReloading = true;
		public static readonly bool KeepReady = true;
		public static readonly bool KeepReadyWhileReloading = true;
		public static readonly bool RangeCrosshair = true;
		public static readonly bool BodyTurnsWhenStanding = true;

		// Body turn toward the camera
		public const float TorsoTurn = 60f;
		public const float BodyTurnRest = 45f;
		public const float StandingSpeed = 1f;
		public const float LookFadeStart = 110f;
		public const float LookFadeEnd = 160f;
		public const float LookUp = 50f;
		public const float LookDown = 60f;
		public const float LookHead = 25f;
		public const float ReadyYawFollow = 0.75f;
		public const float ReadyUpFollow = 0.75f;
		public const float ReadyDownFollow = 0.45f;
		public const float TorsoYawShare = 0.6f;
		public const float TorsoPitchShare = 0.5f;
		public const float SpineShare = 0.45f;
		public const float ChestShare = 0.55f;
		public const float LookSmoothing = 16f;
		public const float LookBlendTime = 0.25f;
		public const float AimBlendTime = 0.2f;

		// Animation, as a share of the clip
		public const float InHandAt = 0.55f;
		public const float DrawEndsAt = 0.86f;
		public const float DrawEndsAtAiming = 0.7f;
		public const float ShotDoneAt = 0.7f;
		public const float AimAfterShot = 1f;
		public const float EnterTimeout = 0.35f;

		// Placement
		public static readonly Vector3 BackPosition = new Vector3(0.537229f, -0.22f, -0.206845f);
		public static readonly Vector3 BackRotation = new Vector3(-24.7752f, -86.1181f, 90f);
		public static readonly Vector3 MuzzlePoint = new Vector3(-0.024f, 0.0186f, 1.26f);
		public static readonly Vector3 BoltPivot = new Vector3(0.01f, 0.024f, 0.47f);
		public static readonly Vector3 LoadedClipPosition = new Vector3(-0.024f, -0.0145f, 0.54f);
		public static readonly Vector3 BoltOpenPosition = new Vector3(-0.0048f, 0.0488f, 0.385f);
		public const float BoltOpenAngle = 50f;
		public static readonly Vector3 SpareClipPosition = new Vector3(0.0588f, 0.1104f, -0.0504f);
		public static readonly Vector3 SpareClipRotation = new Vector3(-0.56f, 90.12f, -0.15f);
		public const float SpareClipSpacing = 0.028f;

		// Ejected clip
		public const float ClipSpeedUp = 2.1f;
		public const float ClipSpeedRight = 1.3f;
		public const float ClipSpeedBack = 0.3f;
		public const float ClipTumble = -14f;
		public const float ClipRoll = 4f;
		public const float ClipStartHeight = 0.05f;
		public const float ClipMass = 0.05f;
		public const float ClipLifetime = 1.1f;

		// Tracer and muzzle
		public const float TracerLength = 5f;
		public const float TracerFrontWidth = 0.035f;
		public const float TracerBackWidth = 0.01f;
		public const float TracerWhite = 0.6f;
		public static readonly bool ShowPellets = false;
		public static readonly bool ShowMuzzleFlash = false;

		// Glint
		public static readonly bool GlintEnabled = true;
		public static readonly bool ShowOwnGlint = false;
		public const float GlintMinSize = 0.6f;
		public const float GlintScreenSize = 0.08f;
		public const float GlintFacingStart = 0.5f;
		public const float GlintSideIntensity = 0.12f;
		public const float GlintZoomTime = 0.15f;
		public static readonly Color GlintColor = Color.white;

		public static readonly Color ClipColor = new Color(0.3f, 0.31f, 0.33f);
		public static readonly Color BrassColor = new Color(0.78f, 0.62f, 0.3f);
		public static readonly Color CopperColor = new Color(0.72f, 0.38f, 0.22f);

		public static float ShortestShotInterval()
		{
			return ChargeMin + ReloadSeconds * ServerReloadShare;
		}
	}
}
