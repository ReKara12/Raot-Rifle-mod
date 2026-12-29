// this mod is made by EfendiRe
using System;
using System.Collections.Generic;
using System.Linq;
using AoTGameUI.Menus;
using AoTGameUI.Menus.CharacterSelect;
using AoTGameUI.Menus.TeamSelect;
using AoTNetworking;
using AoTNetworking.Clients;
using AoTNetworking.Modules;
using AoTNetworking.Modules.Modes;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace RaotRifle
{
	// The card classes have a generic base that cannot be loaded, hence Il2CppRaw.
	internal sealed class RifleCard
	{
		private static readonly List<RifleCard> cards = new List<RifleCard>();

		private readonly Component menu;

		private readonly List<MonoBehaviour> others;

		private readonly MonoBehaviour card;

		private readonly Image portrait;

		private readonly Color portraitColor;

		private readonly GameObject prohibited;

		public static void Add(Component menu)
		{
			try
			{
				// The menu's placeholder cards are still there, the game destroys them at the end of the frame.
				List<MonoBehaviour> others = FindCards(menu).Where(c => c.name.StartsWith("WeaponType_")).ToList();
				if (others.Count < 2)
				{
					Mod.Log.Warning("Weapon cards not found (" + others.Count + ")");
					return;
				}
				cards.Add(new RifleCard(menu, others));
			}
			catch (Exception ex)
			{
				Mod.Log.Error("Could not add the rifle card: " + ex);
			}
		}

		public static void Update()
		{
			for (int i = cards.Count - 1; i >= 0; i--)
			{
				try
				{
					if (cards[i].menu != null && cards[i].card != null)
					{
						cards[i].Poll();
						continue;
					}
				}
				catch (Exception ex)
				{
					Mod.Log.Error("Rifle card: " + ex.Message);
				}
				cards.RemoveAt(i);
			}
		}

		public static void OnSelected(Component menu, WeaponType weapon)
		{
			RifleCard own = cards.Find(c => c.card != null && c.menu != null && c.menu.Pointer == menu.Pointer);
			own?.Highlight(Rifle.Is(weapon));
		}

		private RifleCard(Component menu, List<MonoBehaviour> others)
		{
			this.menu = menu;
			this.others = others;
			MonoBehaviour gun = others[1];
			card = FindCards(UnityEngine.Object.Instantiate(gun.transform, gun.transform.parent))[0];
			card.name = "Rifle_selection_item";
			PlaceAsLast();
			Il2CppRaw.SetInt(card, "<Value>k__BackingField", (int)Rifle.Weapon);
			Il2CppRaw.SetRef(card, "onSelected", Il2CppRaw.GetRef(gun, "onSelected"));
			Il2CppRaw.SetRef(card, "onHovered", Il2CppRaw.GetRef(gun, "onHovered"));
			portrait = new Image(Il2CppRaw.GetRef(card, "portrait"));
			portrait.sprite = RifleAssets.Portrait;
			portraitColor = new Image(Il2CppRaw.GetRef(gun, "portrait")).color;
			prohibited = new Image(Il2CppRaw.GetRef(card, "prohibited")).gameObject;
			new UnityEngine.UI.Button(Il2CppRaw.GetRef(card, "selector")).interactable = true;
			SetHighlight(card, false);
			foreach (TMPro.TMP_Text text in card.GetComponentsInChildren<TMPro.TMP_Text>(true))
			{
				if ((text.text ?? "").Trim() == "2")
				{
					text.text = "4";
				}
			}
		}

		private static List<MonoBehaviour> FindCards(Component root)
		{
			return root.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null && c.GetIl2CppType().Name == "WeaponSelectionItem").ToList();
		}

		private static RectTransform RectOf(Component component)
		{
			return component.transform.Cast<RectTransform>();
		}

		private void PlaceAsLast()
		{
			Vector2 step = RectOf(others[1]).anchoredPosition - RectOf(others[0]).anchoredPosition;
			RectOf(card).anchoredPosition = RectOf(others[others.Count - 1]).anchoredPosition + step;
			foreach (MonoBehaviour c in others.Append(card))
			{
				RectOf(c).anchoredPosition -= step * 0.5f;
			}
			card.transform.SetAsLastSibling();
		}

		// The clone gets no UI events.
		private void Poll()
		{
			if (!card.gameObject.activeInHierarchy)
			{
				return;
			}
			bool allowed = MirrorNetworkHub.MyClientObjectIsSet && RifleTeams.AllowsRifle(MirrorNetworkHub.MyClientObject.SyncTeam, false, true);
			prohibited.SetActive(!allowed);
			if (!allowed)
			{
				return;
			}
			Canvas canvas = card.GetComponentInParent<Canvas>();
			Camera camera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
			bool over = RectTransformUtility.RectangleContainsScreenPoint(RectOf(card), Input.mousePosition, camera);
			portrait.color = over ? new Color(1f, 1f, 1f, portraitColor.a) : portraitColor;
			if ((over && Input.GetMouseButtonDown(0)) || Input.GetKeyDown(KeyCode.Alpha4))
			{
				menu.TryCast<CharacterSelectionMenu>()?.OnWeaponSelected(Rifle.Weapon);
				menu.TryCast<WeaponSwapMenu>()?.OnSelected(Rifle.Weapon);
			}
		}

		private void Highlight(bool rifle)
		{
			try
			{
				if (rifle)
				{
					others.ForEach(other => SetHighlight(other, false));
				}
				SetHighlight(card, rifle);
			}
			catch (Exception ex)
			{
				Mod.Log.Error("Rifle card highlight: " + ex.Message);
			}
		}

		private static void SetHighlight(MonoBehaviour card, bool on)
		{
			if (card != null)
			{
				Il2CppRaw.InvokeBool(card, "SetHighlight", on);
			}
		}
	}

	[HarmonyPatch(typeof(CharacterSelectionMenu), "Awake")]
	internal static class Patch_CharacterSelectionMenuAwake
	{
		private static void Postfix(CharacterSelectionMenu __instance)
		{
			RifleCard.Add(__instance);
		}
	}

	[HarmonyPatch(typeof(WeaponSwapMenu), "Awake")]
	internal static class Patch_WeaponSwapMenuAwake
	{
		private static void Postfix(WeaponSwapMenu __instance)
		{
			RifleCard.Add(__instance);
		}
	}

	[HarmonyPatch(typeof(CharacterSelectionMenu), nameof(CharacterSelectionMenu.OnWeaponSelected))]
	internal static class Patch_CharacterSelectionMenuOnWeaponSelected
	{
		private static void Postfix(CharacterSelectionMenu __instance, WeaponType weapon)
		{
			RifleCard.OnSelected(__instance, weapon);
		}
	}

	[HarmonyPatch(typeof(WeaponSwapMenu), nameof(WeaponSwapMenu.OnSelected))]
	internal static class Patch_WeaponSwapMenuOnSelected
	{
		private static void Postfix(WeaponSwapMenu __instance, WeaponType weapon)
		{
			RifleCard.OnSelected(__instance, weapon);
		}
	}

	internal static class RifleTeamIcon
	{
		private const string NAME = "icon_rifle";

		public static void Add(TeamSelectionItem item)
		{
			Transform spear = item.spearDisabled.transform.parent;
			GameObject icon = UnityEngine.Object.Instantiate(spear.gameObject, spear.parent);
			icon.name = NAME;
			icon.GetComponent<Image>().sprite = RifleAssets.Portrait;
			icon.AddComponent<LayoutElement>().preferredWidth = spear.GetComponent<Image>().preferredWidth;
			icon.transform.Find(item.spearAttacksContent.name).gameObject.SetActive(false);
			icon.transform.Find(item.spearLimit.name).gameObject.SetActive(false);
		}

		public static void Refresh(TeamSelectionItem item)
		{
			Transform icon = item.spearDisabled.transform.parent.parent.Find(NAME);
			if (icon != null)
			{
				icon.Find(item.spearDisabled.name).gameObject.SetActive(!RifleTeams.AllowsRifle(item.Team, false, true));
			}
		}
	}

	[HarmonyPatch(typeof(TeamSelectionItem), nameof(TeamSelectionItem.Initialize))]
	internal static class Patch_TeamSelectionItemInitialize
	{
		private static void Postfix(TeamSelectionItem __instance)
		{
			RifleTeamIcon.Add(__instance);
			RifleTeamIcon.Refresh(__instance);
		}
	}

	[HarmonyPatch(typeof(TeamSelectionItem), nameof(TeamSelectionItem.CheckWeaponPermissions))]
	internal static class Patch_CheckWeaponPermissions
	{
		private static void Postfix(TeamSelectionItem __instance)
		{
			RifleTeamIcon.Refresh(__instance);
		}
	}

	// The game's Enum.IsDefined check rejects id 4.
	[HarmonyPatch(typeof(MirrorTeamCharacterModule), nameof(MirrorTeamCharacterModule.HandleWeaponRequest))]
	internal static class Patch_HandleWeaponRequest
	{
		private static bool Prefix(MirrorTeamCharacterModule __instance, MirrorTeamCharacterModule.RequestWeaponChangeMessage message)
		{
			if (RifleVersion.Read(message))
			{
				return false;
			}
			if (message.requested != RifleTuning.WeaponId)
			{
				return true;
			}
			try
			{
				if (!MirrorClientModule.TryGetClient(message.id, out MirrorClientObject client) || client == null)
				{
					return false;
				}
				if (Rifle.Is(client))
				{
					__instance.weaponRequestQueue.Remove(message.id);
					return false;
				}
				if (!RifleTeams.AllowsRifle(client.SyncTeam, false, true))
				{
					return false;
				}
				if (client.Player != null && client.Player.IsActive && client.Player.CharacterObject.Data.StateData.InteractType != InteractionType.SwapWeapon)
				{
					__instance.weaponRequestQueue[message.id] = Rifle.Weapon;
					return false;
				}
				__instance.SetClientWeaponSafe(client, Rifle.Weapon);
			}
			catch (Exception ex)
			{
				Mod.Log.Error("Rifle request: " + ex);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(CombatTrainingModeBase), nameof(CombatTrainingModeBase.GetNextDummyType))]
	internal static class Patch_GetNextDummyType
	{
		private static void Postfix(ref WeaponType __result)
		{
			if (__result == WeaponType.None && MirrorNetworkHub.MyClientObjectIsSet && Rifle.Is(MirrorNetworkHub.MyClientObject))
			{
				__result = WeaponType.Gun;
			}
		}
	}
}
