// this mod is made by EfendiRe
using UnityEngine;

namespace RaotRifle
{
	internal static class RifleAccuracy
	{
		private static float SpeedPenalty(float speed)
		{
			return Mathf.InverseLerp(RifleTuning.PenaltySpeedMin, RifleTuning.PenaltySpeedMax, speed);
		}

		public static float AimTimeMultiplier(float speed)
		{
			return Mathf.Lerp(1f, RifleTuning.FastAimTimeMultiplier, SpeedPenalty(speed));
		}

		public static float HitRadius(float speed, float charge)
		{
			return Mathf.Lerp(RifleTuning.HitRadiusStill, RifleTuning.HitRadiusFast, SpeedPenalty(speed)) * Mathf.Lerp(RifleTuning.MinChargeRadiusMultiplier, 1f, charge);
		}

		public static float HitRadiusAt(float radius, float distance)
		{
			return (distance < RifleTuning.NearDistance) ? radius * RifleTuning.NearRadiusMultiplier : radius;
		}
	}
}
