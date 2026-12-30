// this mod is made by EfendiRe
using System;
using System.Runtime.InteropServices;
using AoTGameData;
using AoTNetworking;
using AoTNetworking.Clients;
using AoTNetworking.Modules;
using AoTNetworking.Modules.TeamChar;
using HarmonyLib;
using Player.Managers;
using Player.Managers.Combat;

namespace RaotRifle
{
	// The Linux game is compiled with link-time optimisation. Functions are copied into their callers, where a
	// patch does not reach them, and unused arguments arrive as garbage, which Harmony cannot take.
	internal static unsafe class LinuxHooks
	{
		private const string RIFLE_NAME = "Rifle";

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate IntPtr GetName(IntPtr enumType, IntPtr value, IntPtr method);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate byte IsValidForTeam(IntPtr unused, MilitaryRegiment team, WeaponType weapon, IntPtr method);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate WeaponType AutoSelectForTeam(IntPtr unused, MilitaryRegiment team, IntPtr method);

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		private delegate byte IsOptionSelectable(IntPtr unused, IntPtr player, MilitaryRegiment from, MilitaryRegiment to, IntPtr method);

		private static readonly GetName getName = OnGetName;

		private static readonly IsValidForTeam isValid = OnIsValidForTeam;

		private static readonly AutoSelectForTeam autoSelect = OnAutoSelectForTeam;

		private static readonly IsOptionSelectable isSelectable = OnIsOptionSelectable;

		private static GetName originalGetName;

		private static IsValidForTeam originalIsValid;

		private static AutoSelectForTeam originalAutoSelect;

		private static IsOptionSelectable originalIsSelectable;

		private static IntPtr weaponEnum;

		public static void Apply()
		{
			weaponEnum = Il2CppType.Of<WeaponType>().Pointer;
			originalGetName = Il2CppRaw.Hook(typeof(Il2CppSystem.Enum), nameof(Il2CppSystem.Enum.GetName), getName);
			originalIsValid = Il2CppRaw.Hook(typeof(WeaponSelectionManager), nameof(WeaponSelectionManager.IsValidForTeam), isValid);
			originalAutoSelect = Il2CppRaw.Hook(typeof(WeaponSelectionManager), nameof(WeaponSelectionManager.AutoSelectForTeam), autoSelect);
			originalIsSelectable = Il2CppRaw.Hook(typeof(TeamSelectionManager), nameof(TeamSelectionManager.IsOptionSelectable), isSelectable);
		}

		// GetGearDef looks a weapon up by its enum name and is copied into 15 places.
		private static IntPtr OnGetName(IntPtr enumType, IntPtr value, IntPtr method)
		{
			if (enumType == weaponEnum && value != IntPtr.Zero && *(byte*)IL2CPP.il2cpp_object_unbox(value) == RifleTuning.WeaponId)
			{
				try
				{
					var library = DataDefManager.gearHandler.library;
					if (!library.ContainsKey(RIFLE_NAME))
					{
						library.Add(RIFLE_NAME, RifleDefs.Gear);
					}
					return IL2CPP.ManagedStringToIl2Cpp(RIFLE_NAME);
				}
				catch (Exception e)
				{
					Mod.Log.Error("Rifle definition: " + e);
				}
			}
			return originalGetName(enumType, value, method);
		}

		private static byte OnIsValidForTeam(IntPtr unused, MilitaryRegiment team, WeaponType weapon, IntPtr method)
		{
			bool result = false;
			try
			{
				if (!Patch_IsValidForTeam.Prefix(team, weapon, ref result))
				{
					return result ? (byte)1 : (byte)0;
				}
			}
			catch (Exception e)
			{
				Mod.Log.Error("Team weapon check: " + e);
			}
			return originalIsValid(unused, team, weapon, method);
		}

		private static WeaponType OnAutoSelectForTeam(IntPtr unused, MilitaryRegiment team, IntPtr method)
		{
			WeaponType result = WeaponType.None;
			try
			{
				if (!Patch_AutoSelectForTeam.Prefix(team, ref result))
				{
					return result;
				}
			}
			catch (Exception e)
			{
				Mod.Log.Error("Team weapon choice: " + e);
			}
			return originalAutoSelect(unused, team, method);
		}

		// Holds a copy of AnyTeamWeaponsAvailable, so a team with only the rifle could not be joined.
		private static byte OnIsOptionSelectable(IntPtr unused, IntPtr player, MilitaryRegiment from, MilitaryRegiment to, IntPtr method)
		{
			byte result = originalIsSelectable(unused, player, from, to, method);
			try
			{
				if (result == 0 && to != MilitaryRegiment.None && OnlyRifle(to) && CanJoin(from, to))
				{
					return 1;
				}
			}
			catch (Exception e)
			{
				Mod.Log.Error("Team choice: " + e);
			}
			return result;
		}

		private static bool OnlyRifle(MilitaryRegiment team)
		{
			var settings = GameModeInfo.Settings.Team;
			foreach (WeaponType weapon in new[] { WeaponType.Sword, WeaponType.Gun, WeaponType.Spear })
			{
				if (settings.TeamAllowsWeapon(team, weapon, false, true))
				{
					return false;
				}
			}
			return RifleTeams.AllowsRifle(team, false, true);
		}

		// The rest of the game's own check.
		private static bool CanJoin(MilitaryRegiment from, MilitaryRegiment to)
		{
			var settings = GameModeInfo.Settings.Team;
			var module = AoTNetworkModule.GetInstance<MirrorTeamCharacterModule>();
			if (!settings.allowTeamSelection || module.IsTeamJoinBlocked(to) || !module.IsTeamInGame(to))
			{
				return false;
			}
			if (!settings.autoTeamBalance || GameModeInfo.ActiveTeamCount <= 1)
			{
				return true;
			}
			var counts = module.GetTeamPlayerCounts();
			int target = counts[to] - ((from == to) ? 1 : 0);
			foreach (var pair in counts)
			{
				int count = pair.Value - ((pair.Key == from) ? 1 : 0);
				if (pair.Key != to && !module.IsTeamJoinBlocked(pair.Key) && count < target)
				{
					return false;
				}
			}
			return true;
		}
	}

	// Holds a copy of AnyTeamWeaponsAvailable too.
	[HarmonyPatch(typeof(MirrorTeamCharacterModule), nameof(MirrorTeamCharacterModule.MirrorClientModule_OnClientChangedWeapon))]
	internal static class Patch_OnClientChangedWeapon
	{
		private static bool Prefix(MirrorClientObject player)
		{
			return !RifleTeams.AllowsRifle(player.SyncTeam, true, true);
		}
	}

	// HandlePoiseAfterAttack is copied into both callers, so the shared patch never runs. This stops what it calls.
	[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.AttackEvent_OnAttackFinish))]
	internal static class Patch_OnAttackFinish
	{
		public static bool KeepReady;

		private static void Prefix(CombatManager __instance)
		{
			KeepReady = RifleTuning.KeepReady && Rifle.Is(__instance.Main);
		}

		private static void Postfix()
		{
			KeepReady = false;
		}
	}

	[HarmonyPatch(typeof(CombatManager), nameof(CombatManager.AttackEvent_OnDoubleAttackFinish))]
	internal static class Patch_OnDoubleAttackFinish
	{
		private static void Prefix(CombatManager __instance)
		{
			Patch_OnAttackFinish.KeepReady = RifleTuning.KeepReady && Rifle.Is(__instance.Main);
		}

		private static void Postfix()
		{
			Patch_OnAttackFinish.KeepReady = false;
		}
	}

	[HarmonyPatch(typeof(PlayerCombatPoiseHandler), nameof(PlayerCombatPoiseHandler.ActivateCooldown))]
	internal static class Patch_ActivateCooldown
	{
		private static bool Prefix()
		{
			return !Patch_OnAttackFinish.KeepReady;
		}
	}

	[HarmonyPatch(typeof(PlayerCombatPoiseHandler), nameof(PlayerCombatPoiseHandler.Reset))]
	internal static class Patch_PoiseReset
	{
		private static bool Prefix()
		{
			return !Patch_OnAttackFinish.KeepReady;
		}
	}
}
