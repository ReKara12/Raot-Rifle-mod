// this mod is made by EfendiRe
using AoTGameUI.GameModeHUD;
using AoTNetworking.Clients;
using HarmonyLib;
using UnityEngine;

namespace RaotRifle
{
	// Rifle hits travel as APG hits.
	internal static class RifleFeed
	{
		public static bool Handle(EventFeed feed, MirrorClientObject shooter, MirrorClientObject target, AttackType type, bool isAggressor, EventIcon apgIcon, Sprite icon)
		{
			if (!isAggressor || type != AttackType.ApgGun || target == null || !Rifle.Is(shooter))
			{
				return true;
			}
			feed.AddNewMessage(shooter, target, apgIcon).icon.sprite = icon;
			return false;
		}
	}

	[HarmonyPatch(typeof(EventFeed), nameof(EventFeed.EventDispatcher_OnCombatAttackEvent))]
	internal static class Patch_EventFeedKill
	{
		private static bool Prefix(EventFeed __instance, MirrorClientObject self, MirrorClientObject other, AttackType type, bool isAggressor)
		{
			return RifleFeed.Handle(__instance, self, other, type, isAggressor, EventIcon.KillApgSingle, RifleAssets.KillIcon);
		}
	}

	[HarmonyPatch(typeof(EventFeed), nameof(EventFeed.EventDispatcher_OnCombatParryEvent))]
	internal static class Patch_EventFeedParry
	{
		private static bool Prefix(EventFeed __instance, MirrorClientObject self, MirrorClientObject other, AttackType type, bool isAggressor)
		{
			return RifleFeed.Handle(__instance, self, other, type, isAggressor, EventIcon.ParryApgSingle, RifleAssets.ParryIcon);
		}
	}
}
