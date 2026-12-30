// this mod is made by EfendiRe
using System;
using System.Collections.Generic;
using AoTGameData.GameModeDefData;
using AoTGameUI.Hosting;
using AoTNetworking;
using AoTNetworking.Modules;
using AoTNetworking.Modules.TeamChar;
using AoTNetworking.Weapons;
using HarmonyLib;
using RaotServices.LobbyPresets;
using UnhollowerBaseLib;
using UnityEngine;
using UnityEngine.UI;

namespace RaotRifle
{
	// swordSpin is synced to every client and no host menu sets it, so it carries the rifle permission.
	internal static class RifleTeams
	{
		private static readonly Dictionary<MilitaryRegiment, float> limits = new Dictionary<MilitaryRegiment, float>();

		public static void SetLimit(MilitaryRegiment team, float limit)
		{
			limits[team] = limit;
		}

		private static bool TryGetLoadout(MilitaryRegiment team, out TeamSettings.EquipmentLoadout loadout)
		{
			bool found = team != MilitaryRegiment.None && GameModeInfo.IsLoaded && GameModeInfo.GetTeamNumber(team) >= 0;
			loadout = found ? GameModeInfo.Settings.Team.GetTeamEquipment(team) : null;
			return found;
		}

		public static bool AllowsRifle(MilitaryRegiment team, bool checkSelf, bool checkInactive)
		{
			if (!TryGetLoadout(team, out TeamSettings.EquipmentLoadout loadout) || !loadout.swordPerms.allowSpin)
			{
				return false;
			}
			if (!Mirror.NetworkServer.active || !loadout.weaponLimitsEnabled || !limits.TryGetValue(team, out float limit))
			{
				return true;
			}
			return GameModeInfo.Settings.Team.GetTeamPlayerWeapons(team, Rifle.Weapon, checkSelf, checkInactive) < limit;
		}

		public static bool AllowsSwords(MilitaryRegiment team)
		{
			return TryGetLoadout(team, out TeamSettings.EquipmentLoadout loadout) && (loadout.swordPerms.allowLunge || loadout.swordPerms.allowThrow);
		}
	}

	internal class RifleTeamRow
	{
		private const float ITEM_SCALE = 0.85f;

		private static readonly Dictionary<IntPtr, RifleTeamRow> rows = new Dictionary<IntPtr, RifleTeamRow>();

		private readonly TeamRow row;

		private readonly WeaponSettingItem setting;

		private readonly Slider limit;

		private readonly HorizontalLayoutGroup items;

		private bool limitsWereEnabled;

		private RifleTeamRow(TeamRow row)
		{
			this.row = row;
			items = row.spearSetting.transform.parent.GetComponent<HorizontalLayoutGroup>();
			items.childScaleWidth = true;
			setting = AddSetting();
			limit = AddLimit();
			FitItems();
		}

		public bool Allowed
		{
			get => setting.mainButtonToggle.IsOn;
			set => setting.mainButtonToggle.IsOn = value;
		}

		public float Limit
		{
			get => limit.value;
			set => limit.value = value;
		}

		public static void Add(TeamRow row)
		{
			rows[row.Pointer] = new RifleTeamRow(row);
		}

		public static RifleTeamRow Of(TeamRow row)
		{
			return (rows.TryGetValue(row.Pointer, out RifleTeamRow rifle) && rifle.setting != null) ? rifle : null;
		}

		public static IEnumerable<RifleTeamRow> In(HostSelection host)
		{
			for (int i = 0; i < host.rows.Count; i++)
			{
				RifleTeamRow rifle = Of(host.rows[i]);
				if (rifle != null)
				{
					yield return rifle;
				}
			}
		}

		private WeaponSettingItem AddSetting()
		{
			WeaponSettingItem item = UnityEngine.Object.Instantiate(row.spearSetting.gameObject, items.transform).GetComponent<WeaponSettingItem>();
			item.name = "Rifles";
			item.mainButtonToggle.transform.Find("image background/image icon").GetComponent<Image>().sprite = RifleAssets.Portrait;
			item.Initialize();
			item.SetAttackStatesDefault();
			// Without hover areas the spear's attack list never opens.
			item.rects.Clear();
			item.add_OnChanged((Action<WeaponSettingItem>)(_ => OnToggled()));
			return item;
		}

		private Slider AddLimit()
		{
			RectTransform content = row.spearLimit.transform.parent.Cast<RectTransform>();
			Slider slider = UnityEngine.Object.Instantiate(row.spearLimit.gameObject, content).GetComponent<Slider>();
			slider.name = "slider rifles";
			slider.transform.Find("title").GetComponent<TMPro.TMP_Text>().text = "Rifles:";
			GrowSection(content, slider.transform.Cast<RectTransform>().sizeDelta.y + content.GetComponent<VerticalLayoutGroup>().spacing);
			return slider;
		}

		private void FitItems()
		{
			items.spacing = 0f;
			for (int i = 0; i < items.transform.childCount; i++)
			{
				items.transform.GetChild(i).localScale = Vector3.one * ITEM_SCALE;
			}
		}

		private static void GrowSection(Transform content, float height)
		{
			RectTransform section = content.parent.Cast<RectTransform>();
			section.sizeDelta += new Vector2(0f, height);
			section.Find("divider").Cast<RectTransform>().anchoredPosition -= new Vector2(0f, height);
		}

		private void OnToggled()
		{
			RefreshLimit();
			row.onChanged?.Invoke();
		}

		public void RefreshLimit()
		{
			limit.minValue = row.spearLimit.minValue;
			limit.maxValue = row.spearLimit.maxValue;
			if (row.WeaponLimitsEnabled && !limitsWereEnabled)
			{
				limit.value = limit.maxValue;
			}
			limitsWereEnabled = row.WeaponLimitsEnabled;
			limit.interactable = row.WeaponLimitsEnabled && Allowed;
		}

		public void RefreshAmmo()
		{
			float fraction = row.startingAmmo.normalizedValue;
			int spare = (fraction > 0f) ? Mathf.Clamp(Mathf.RoundToInt(RifleTuning.SpareRounds * fraction), 1, RifleTuning.SpareRounds) : 0;
			setting.SetAmmoCount(spare + (row.weaponsStartLoaded.isOn ? 1 : 0));
		}
	}

	[HarmonyPatch(typeof(TeamRow), nameof(TeamRow.Initialize))]
	internal static class Patch_TeamRowInitialize
	{
		private static void Postfix(TeamRow __instance)
		{
			RifleTeamRow.Add(__instance);
		}
	}

	[HarmonyPatch(typeof(TeamRow), nameof(TeamRow.SetForMode))]
	internal static class Patch_TeamRowSetForMode
	{
		private static void Postfix(TeamRow __instance)
		{
			RifleTeamRow rifle = RifleTeamRow.Of(__instance);
			if (rifle != null)
			{
				rifle.Allowed = true;
				rifle.RefreshLimit();
			}
		}
	}

	[HarmonyPatch(typeof(TeamRow), nameof(TeamRow.SetWeaponDisplayAmmoCounts))]
	internal static class Patch_TeamRowAmmoCounts
	{
		private static void Postfix(TeamRow __instance)
		{
			RifleTeamRow.Of(__instance)?.RefreshAmmo();
		}
	}

	[HarmonyPatch(typeof(TeamRow), nameof(TeamRow.OnWeaponLimitsChanged))]
	internal static class Patch_TeamRowWeaponLimits
	{
		private static void Postfix(TeamRow __instance)
		{
			RifleTeamRow.Of(__instance)?.RefreshLimit();
		}
	}

	[HarmonyPatch(typeof(HostSelection), nameof(HostSelection.OnMaxPlayersChanged))]
	internal static class Patch_HostMaxPlayers
	{
		private static void Postfix(HostSelection __instance)
		{
			foreach (RifleTeamRow rifle in RifleTeamRow.In(__instance))
			{
				rifle.RefreshLimit();
			}
		}
	}

	[HarmonyPatch(typeof(HostSelection), nameof(HostSelection.GetCurrentTeamData))]
	internal static class Patch_HostTeamData
	{
		private static void Postfix(HostSelection __instance, Il2CppStructArray<GameModeTeamData> __result)
		{
			for (int i = 0; i < __result.Length; i++)
			{
				TeamRow row = __instance.rows[i];
				RifleTeamRow rifle = RifleTeamRow.Of(row);
				if (rifle != null)
				{
					GameModeTeamData team = __result[i];
					team.swordSpin = rifle.Allowed;
					__result[i] = team;
					RifleTeams.SetLimit(row.Regiment, rifle.Limit);
				}
			}
		}
	}

	[HarmonyPatch(typeof(HostSelection), nameof(HostSelection.MatchTeams))]
	internal static class Patch_HostMatchTeams
	{
		private static void Postfix(HostSelection __instance, TeamRow mainRow)
		{
			RifleTeamRow main = RifleTeamRow.Of(mainRow);
			if (main == null)
			{
				return;
			}
			__instance.changedByMatching = true;
			foreach (RifleTeamRow rifle in RifleTeamRow.In(__instance))
			{
				rifle.Allowed = main.Allowed;
				rifle.Limit = main.Limit;
			}
			__instance.changedByMatching = false;
		}
	}

	[HarmonyPatch(typeof(HostSelection), nameof(HostSelection.LoadPresetInternal))]
	internal static class Patch_HostLoadPreset
	{
		private static void Postfix(HostSelection __instance, PresetLobbyData preset)
		{
			int count = Mathf.Min(__instance.rows.Count, preset.teamData.Length);
			for (int i = 0; i < count; i++)
			{
				RifleTeamRow rifle = RifleTeamRow.Of(__instance.rows[i]);
				if (rifle != null)
				{
					rifle.Allowed = preset.teamData[i].swordSpin;
				}
			}
		}
	}

	// With swordSpin on, the game wants both mouse buttons for any sword attack.
	[HarmonyPatch(typeof(SwordsPermission), nameof(SwordsPermission.IsPermitted))]
	internal static class Patch_SwordsIsPermitted
	{
		private static void Postfix(AttackType type, bool isDouble, ref bool __result)
		{
			if (type == AttackType.SwordLunge && isDouble)
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(TeamSettings), nameof(TeamSettings.TeamAllowsWeapon))]
	internal static class Patch_TeamAllowsWeapon
	{
		private static bool Prefix(MilitaryRegiment team, WeaponType weapon, bool checkSelf, bool checkInactive, ref bool __result)
		{
			if (Rifle.Is(weapon))
			{
				__result = RifleTeams.AllowsRifle(team, checkSelf, checkInactive);
				return false;
			}
			if (weapon == WeaponType.Sword && !RifleTeams.AllowsSwords(team))
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(TeamSettings), nameof(TeamSettings.AnyTeamWeaponsAvailable))]
	internal static class Patch_AnyTeamWeaponsAvailable
	{
		private static void Postfix(MilitaryRegiment team, bool checkSelf, ref bool __result)
		{
			__result = __result || RifleTeams.AllowsRifle(team, checkSelf, true);
		}
	}

#if !LINUX
	[HarmonyPatch(typeof(WeaponSelectionManager), nameof(WeaponSelectionManager.IsValidForTeam))]
#endif
	internal static class Patch_IsValidForTeam
	{
		internal static bool Prefix(MilitaryRegiment team, WeaponType weapon, ref bool __result)
		{
			if (!Rifle.Is(weapon))
			{
				return true;
			}
			__result = RifleTeams.AllowsRifle(team, false, true);
			return false;
		}
	}

	// The game picks from an empty list when only the rifle is allowed.
#if !LINUX
	[HarmonyPatch(typeof(WeaponSelectionManager), nameof(WeaponSelectionManager.AutoSelectForTeam))]
#endif
	internal static class Patch_AutoSelectForTeam
	{
		internal static bool Prefix(MilitaryRegiment team, ref WeaponType __result)
		{
			if (!RifleTeams.AllowsRifle(team, false, true))
			{
				return true;
			}
			TeamSettings settings = GameModeInfo.Settings.Team;
			foreach (WeaponType weapon in new[] { WeaponType.Sword, WeaponType.Gun, WeaponType.Spear })
			{
				if (settings.TeamAllowsWeapon(team, weapon, false, true))
				{
					return true;
				}
			}
			__result = Rifle.Weapon;
			return false;
		}
	}
}
