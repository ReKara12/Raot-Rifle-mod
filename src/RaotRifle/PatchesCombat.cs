// this mod is made by EfendiRe
using System;
using System.Collections.Generic;
using AoTGameData;
using AoTGameEngine.Audio;
using AoTGameEngine.Character;
using AoTGameEngine.Character.CharIK;
using AoTGameEngine.Input;
using HarmonyLib;
using Player;
using Player.Cameras;
using Player.Controllers;
using Player.Managers;
using Player.DataContainers;
using Player.Managers.Combat;
using Player.Managers.Locomotion;
using UnityEngine;

namespace RaotRifle
{
	[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.OnWeaponChanged))]
	internal static class Patch_OnWeaponChanged
	{
		private static bool Prefix(CombatManager __instance)
		{
			PlayerMain main = __instance.Main;
			if (!Rifle.Is(main))
			{
				return true;
			}
			__instance.UnregisterEvents();
			AttackDef def = RifleDefs.Attack;
			__instance._AttackDefL_k__BackingField = def;
			__instance._AttackDefR_k__BackingField = def;
			__instance._PoiseHandler_k__BackingField = new ApgGunPoise(main);
			__instance._ParryHandler_k__BackingField = new DefaultParry(main);
			__instance._ChargeHandler_k__BackingField = new DefaultCharge(main, def, def);
			__instance._AttackHandlerLeft_k__BackingField = NewShot(main, Button.LeftAction, TernarySide.Left);
			__instance._AttackHandlerRight_k__BackingField = NewShot(main, Button.RightAction, TernarySide.Right);
			__instance._AttackHandlerDouble_k__BackingField = new EmptyAttack(main, Button.None, TernarySide.Middle);
			__instance.RegisterEvents();
			return false;
		}

		private static ApgGunShotSingleAttack NewShot(PlayerMain main, Button button, TernarySide side)
		{
			return new ApgGunShotSingleAttack(main, button, side) { _AttackDef_k__BackingField = RifleDefs.Attack };
		}
	}

	// Left bar fires, right bar zooms.
	[HarmonyPatch(typeof(PlayerCombatChargeSubHandler), nameof(PlayerCombatChargeSubHandler.CheckForAttack))]
	internal static class Patch_CheckForAttack
	{
		private static readonly Dictionary<IntPtr, bool> held = new Dictionary<IntPtr, bool>();

		private static bool Prefix(PlayerCombatChargeSubHandler __instance, bool isOtherAttackCharging, bool isOtherAttackActive, ref bool attackIsQueued, ref bool __result)
		{
			PlayerMain main = __instance.main;
			if (!Rifle.Is(main))
			{
				return true;
			}
			IntPtr key = __instance.Pointer;
			bool fires = __instance.Side == TernarySide.Left;
			bool holding = InputManager.Instance.GetButtonHold(fires ? Button.LeftAction : Button.RightAction);
			held.TryGetValue(key, out bool wasHolding);
			__result = CanCharge(main, fires) && __instance.CanAttack(isOtherAttackCharging, isOtherAttackActive);
			if (!__result || (!holding && !wasHolding))
			{
				__instance.ChargeActive = false;
				attackIsQueued = false;
				held[key] = false;
				return false;
			}
			if (holding && !__instance.ChargeActive)
			{
				__instance.ChargeActive = true;
				__instance.onChargeBegin?.Invoke();
			}
			var range = __instance.GetActiveChargeTimeRange();
			if (!fires)
			{
				attackIsQueued = false;
				if (holding)
				{
					AddCharge(__instance, Time.deltaTime, range.max);
				}
				else
				{
					__instance.ChargeActive = false;
				}
			}
			else if (!attackIsQueued)
			{
				if (holding)
				{
					AddCharge(__instance, Time.deltaTime / RifleAccuracy.AimTimeMultiplier(main.Data.PhysicsCache.VelocityMagnitude), range.max);
				}
				// A full bar fires by itself, a released one from the minimum on.
				attackIsQueued = __instance.attackChargeTime >= (holding ? range.max : range.min);
				if (!holding && !attackIsQueued)
				{
					__instance.ChargeActive = false;
				}
				holding = holding && !attackIsQueued;
			}
			held[key] = holding;
			return false;
		}

		private static bool CanCharge(PlayerMain main, bool fires)
		{
			if ((main.Data.GearData.IsDoubleHooked && !RifleTuning.AllowDoubleHookedShot) || main.Data.StateData.IsReloading)
			{
				return false;
			}
			RifleRig rig = RifleRig.Of(main.Character);
			return !fires || rig == null || rig.ReadyToFire;
		}

		private static void AddCharge(PlayerCombatChargeSubHandler handler, float seconds, float full)
		{
			handler.attackChargeTime = Mathf.Min(full, Mathf.Max(0f, handler.attackChargeTime) + seconds);
		}
	}

	[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.CheckForAttackRelease))]
	internal static class Patch_CheckForAttackRelease
	{
		private static bool Prefix(CombatManager __instance)
		{
			if (!Rifle.Is(__instance.Main))
			{
				return true;
			}
			__instance.attackQueuedR = false;
			if (__instance.attackQueuedL)
			{
				__instance.DequeueAttack(true, true);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(LocalPlayerState), nameof(LocalPlayerState.CanFireHooks))]
	internal static class Patch_CanFireHooks
	{
		private static void Postfix(LocalPlayerState __instance, ref bool __result)
		{
			if (!__result)
			{
				return;
			}
			PlayerMain main = __instance.main;
			if (Rifle.Is(main))
			{
				bool reloading = __instance.IsReloading;
				__result = reloading ? RifleTuning.AllowHooksWhileReloading : RifleTuning.AllowHooksInHand || !Rifle.InHands(__instance);
			}
		}
	}

	// Only while standing: turning a moving body would change the run direction.
	[HarmonyPatch(typeof(RotationManager), nameof(RotationManager.Update))]
	internal static class Patch_RotationManagerUpdate
	{
		private static void Postfix(RotationManager __instance)
		{
			PlayerMain main = __instance.Main;
			if (!RifleTuning.BodyTurnsWhenStanding || !__instance.Active || !Rifle.Is(main) || !IsStanding(main) || !WantsToAim(main))
			{
				return;
			}
			Vector3 forward = Vector3.ProjectOnPlane(main.transform.forward, Vector3.up);
			Vector3 look = Vector3.ProjectOnPlane(main.PlayerCamera.forward, Vector3.up);
			float yaw = Vector3.SignedAngle(forward, look, Vector3.up);
			if (Mathf.Abs(yaw) > RifleTuning.TorsoTurn)
			{
				Vector3 facing = Quaternion.AngleAxis(yaw - Mathf.Sign(yaw) * Mathf.Min(RifleTuning.BodyTurnRest, RifleTuning.TorsoTurn), Vector3.up) * forward;
				__instance.RotatePlayer(RotationType.ActionOverride, facing.normalized, Vector3.up);
			}
		}

		private static bool IsStanding(PlayerMain main)
		{
			var state = main.Data.StateData;
			return state.IsGrounded && !state.IsPerformingAction && !state.IsSliding && !main.Data.InputData.IsMovingHorz() && main.Data.PhysicsCache.VelocityMagnitudeXZ < RifleTuning.StandingSpeed;
		}

		private static bool WantsToAim(PlayerMain main)
		{
			if (!Rifle.InHands(main.Data.StateData))
			{
				return false;
			}
			RifleRig rig = RifleRig.Of(main.Character);
			return (rig != null && rig.Aiming) || InputManager.Instance.GetButtonHold(Button.LeftAction) || InputManager.Instance.GetButtonHold(Button.RightAction);
		}
	}

	[HarmonyPatch(typeof(Player.HUD.CrosshairHandlerHUD), nameof(Player.HUD.CrosshairHandlerHUD.LateUpdate))]
	internal static class Patch_CrosshairLateUpdate
	{
		private static void Postfix(Player.HUD.CrosshairHandlerHUD __instance)
		{
			PlayerMain main = PlayerMain.Instance;
			if (!RifleTuning.RangeCrosshair || !Rifle.Is(main) || __instance.centerCH == null || !Rifle.InHands(main.Data.StateData))
			{
				return;
			}
			Vector3 point = main.Data.StateData.CameraLookAtPoint;
			bool inRange = point == Vector3.zero || (point - main.transform.position).sqrMagnitude <= RifleTuning.Range * RifleTuning.Range;
			__instance.centerCH.SetMode(inRange ? Player.HUD.CrosshairElement.Mode.Valid : Player.HUD.CrosshairElement.Mode.Blocked);
		}
	}

	// The game looks for the aim point only within hook range, a third of the rifle's.
	[HarmonyPatch(typeof(HooksManager), nameof(HooksManager.LateUpdate))]
	internal static class Patch_AimPoint
	{
		private static void Postfix(HooksManager __instance)
		{
			PlayerMain main = __instance.Main;
			if (!Rifle.Is(main) || main.Data.StateData.CameraLookAtPoint != Vector3.zero)
			{
				return;
			}
			Vector3 origin = main.Camera.CameraTargetPosition;
			Vector3 forward = main.PlayerCamera.forward;
			Vector3 point = __instance.GetViewHitPosition(origin, forward, RifleTuning.Range);
			main.Data.StateData.CameraLookAtPoint = (point != Vector3.zero) ? point : origin + forward * (RifleTuning.Range * 0.9f);
		}
	}

	[HarmonyPatch(typeof(ApgGunPoise), nameof(ApgGunPoise.CanPoise))]
	internal static class Patch_CanPoise
	{
		private static void Postfix(ApgGunPoise __instance, ref bool __result)
		{
			PlayerMain main = __instance.main;
			if (!__result && RifleTuning.KeepReady && Rifle.Is(main))
			{
				__result = Rifle.InHands(main.Data.StateData) && !main.Data.GearData.IsDoubleHooked;
			}
		}
	}

	[HarmonyPatch(typeof(PlayerCombatPoiseHandler), nameof(PlayerCombatPoiseHandler.CheckForAutoPoiseCancel))]
	internal static class Patch_CheckForAutoPoiseCancel
	{
		private static void Postfix(PlayerCombatPoiseHandler __instance, ref bool __result)
		{
			PlayerMain main = __instance.main;
			if (__result && RifleTuning.KeepReadyWhileReloading && Rifle.Is(main))
			{
				var state = main.Data.StateData;
				__result = !state.IsReloading || state.IsFiringFlare || state.AttackPhase == AttackPhase.Parry;
			}
		}
	}

	[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.HandlePoiseAfterAttack))]
	internal static class Patch_HandlePoiseAfterAttack
	{
		private static bool Prefix(CombatManager __instance)
		{
			return !RifleTuning.KeepReady || !Rifle.Is(__instance.Main);
		}
	}

	[HarmonyPatch(typeof(CharacterIKController), nameof(CharacterIKController.StartGunShot))]
	internal static class Patch_StartGunShot
	{
		private static bool Prefix(CharacterIKController __instance, ref Ray __result)
		{
			CharacterObject character = __instance.character;
			if (!Rifle.Is(character) || character.Data == null)
			{
				return true;
			}
			__result = RifleVisuals.GetShotRay(character);
			return false;
		}
	}

	// RifleLook already turns the spine and head; the game's head look would turn the rifle past the target.
	[HarmonyPatch(typeof(CharacterIKController), nameof(CharacterIKController.UpdateHeadLook))]
	internal static class Patch_UpdateHeadLook
	{
		private static void Postfix(CharacterIKController __instance, ref bool __result)
		{
			CharacterObject character = __instance.character;
			if (__result && !__instance.FlareAimActive && Rifle.Is(character) && Rifle.InHands(character.Data.StateData))
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(ReloadModule), nameof(ReloadModule.CheckIfCanReload))]
	internal static class Patch_CheckIfCanReload
	{
		private static bool Prefix(ReloadModule __instance, ref bool __result)
		{
			PlayerMain main = __instance.manager?.Main;
			if (!Rifle.Is(main))
			{
				return true;
			}
			if ((!main.Data.StateData.IsGrounded && !RifleTuning.AllowAirReload) || (main.Data.GearData.IsEitherHooked && !RifleTuning.AllowHookedReload))
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	// The attack lasts until the bullet is gone; that must not block a dash or roll.
	[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.CanBurstOrDodge))]
	internal static class Patch_CanBurstOrDodge
	{
		private static void Postfix(CombatManager __instance, ref bool __result)
		{
			__result = __result || Rifle.Is(__instance.Main);
		}
	}

	[HarmonyPatch(typeof(BurstManager), nameof(BurstManager.ShouldExitBurst))]
	internal static class Patch_ShouldExitBurst
	{
		private static void Postfix(BurstManager __instance, ref bool __result)
		{
			PlayerMain main = __instance.Main;
			if (!__result || !Rifle.Is(main) || main.EquipmentManager.GasEmpty)
			{
				return;
			}
			var state = main.Data.StateData;
			__result = state.IsGrounded && Vector3.Dot(state.GroundNormal, main.PhysicsCache.VelocityDirection) < -0.5f;
		}
	}

	// The game blocks these during a reload, so they run with the flag off.
	internal static class ReloadMovement
	{
		public static bool Free(PlayerMain main)
		{
			if (!RifleTuning.AllowGasWhileReloading || !Rifle.Is(main) || !main.Data.StateData.IsReloading)
			{
				return false;
			}
			main.Data.StateData.IsReloading = false;
			return true;
		}

		public static void Restore(PlayerMain main, bool freed)
		{
			if (freed)
			{
				main.Data.StateData.IsReloading = true;
			}
		}
	}

	[HarmonyPatch(typeof(BurstManager), nameof(BurstManager.Update))]
	internal static class Patch_BurstWhileReloading
	{
		private static void Prefix(BurstManager __instance, out bool __state)
		{
			__state = ReloadMovement.Free(__instance.Main);
		}

		private static void Postfix(BurstManager __instance, bool __state)
		{
			ReloadMovement.Restore(__instance.Main, __state);
		}
	}

	[HarmonyPatch(typeof(DodgeModule), nameof(DodgeModule.IsQualified))]
	internal static class Patch_DodgeWhileReloading
	{
		private static void Prefix(DodgeModule __instance, out bool __state)
		{
			__state = ReloadMovement.Free(__instance.manager.Main);
		}

		private static void Postfix(DodgeModule __instance, bool __state)
		{
			ReloadMovement.Restore(__instance.manager.Main, __state);
		}
	}

	[HarmonyPatch(typeof(AirLocomotion), nameof(AirLocomotion.FixedUpdate))]
	internal static class Patch_AirSteeringWhileReloading
	{
		private static void Prefix(AirLocomotion __instance, out bool __state)
		{
			__state = ReloadMovement.Free(__instance.main);
		}

		private static void Postfix(AirLocomotion __instance, bool __state)
		{
			ReloadMovement.Restore(__instance.main, __state);
		}
	}

	[HarmonyPatch(typeof(CameraController), nameof(CameraController.GetAttackFactor))]
	internal static class Patch_GetAttackFactor
	{
		private static bool Prefix(CameraController __instance, ref float __result)
		{
			PlayerMain main = __instance.playerScript;
			if (!Rifle.Is(main))
			{
				return true;
			}
			bool aiming = Rifle.InHands(main.Data.StateData) && InputManager.Instance.GetButtonHold(Button.RightAction);
			__result = aiming ? RifleTuning.AimZoomFovMultiplier : 1f;
			return false;
		}
	}

	[HarmonyPatch(typeof(GearSettings), nameof(GearSettings.ReelSpeed))]
	internal static class Patch_ReelSpeed
	{
		private static void Postfix(ref float __result)
		{
			PlayerMain main = PlayerMain.Instance;
			var charge = Rifle.Is(main) ? main.CombatManager?.ChargeHandler : null;
			if (charge != null && (charge.RightHandler.ChargeActive || charge.LeftHandler.ChargeActive))
			{
				__result *= RifleTuning.ReelSpeedMultiplierWhileAiming;
			}
		}
	}

	[HarmonyPatch(typeof(PlayerSoundControllerBase), nameof(PlayerSoundControllerBase.PlayWeaponAction))]
	internal static class Patch_PlayWeaponAction
	{
		private static bool Prefix(PlayerSoundControllerBase __instance, WeaponAction action, Transform followTransform, ref bool __result)
		{
			if (__instance.Data == null || !Rifle.Is(__instance.Data.Character))
			{
				return true;
			}
			__result = false;
			if (!__instance.isInitialized || !__instance.Data.Character.HasItem)
			{
				return false;
			}
			// Shot and reload have their own sounds; the animation events would double them.
			if (action == WeaponAction.Sheathe || action == WeaponAction.Unsheathe)
			{
				__result = RifleSounds.PlayHandling(action, followTransform);
			}
			return false;
		}
	}
}
