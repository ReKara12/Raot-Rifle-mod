// this mod is made by EfendiRe
using AoTNetworking;
using AoTNetworking.Modules;
using Mirror;
using UnityEngine;

namespace RaotRifle
{
	// Tells the server this player's version inside a weapon request. The unmodded game ignores unknown weapon numbers.
	internal static partial class RifleVersion
	{
		public const string Text = "1.1.1";

		// Raise it when players have to update; the host build turns lower numbers away.
		public const int Number = 1;

		private const int FIRST_CODE = 100;

		private const int REPEATS = 4;

		private const float INTERVAL = 1.5f;

		private static uint myId;

		private static int sent;

		private static float nextTime;

		public static void Update()
		{
			HostUpdate();
			if (NetworkServer.active || !MirrorNetworkHub.MyClientObjectIsSet)
			{
				myId = 0;
				return;
			}
			if (myId != MirrorNetworkHub.MyClientId)
			{
				myId = MirrorNetworkHub.MyClientId;
				sent = 0;
			}
			if (sent < REPEATS && Time.unscaledTime >= nextTime)
			{
				sent++;
				nextTime = Time.unscaledTime + INTERVAL;
				NetworkClient.Send(new MirrorTeamCharacterModule.RequestWeaponChangeMessage { id = (ushort)myId, requested = FIRST_CODE + Number });
			}
		}

		public static bool Read(MirrorTeamCharacterModule.RequestWeaponChangeMessage message)
		{
			if (message.requested <= FIRST_CODE || message.requested == byte.MaxValue)
			{
				return false;
			}
			HostReceived(message.id, message.requested - FIRST_CODE);
			return true;
		}

		static partial void HostUpdate();

		static partial void HostReceived(uint clientId, int number);
	}
}
