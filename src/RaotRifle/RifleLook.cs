// this mod is made by EfendiRe
using AoTGameEngine.Character;
using UnityEngine;

namespace RaotRifle
{
	internal sealed class RifleLook
	{
		private const float RAD_TO_DEG = 57.29578f;

		private readonly CharacterObject character;

		private readonly Transform root;

		private readonly Transform model;

		private readonly Transform spine;

		private readonly Transform chest;

		private readonly Transform neck;

		private readonly Transform head;

		private readonly Transform leftArm;

		private readonly Transform rightArm;

		private float weight;

		private float aimWeight;

		private float pitch;

		private float yaw;

		private float headPitch;

		public RifleLook(CharacterObject owner, Transform rifle)
		{
			character = owner;
			root = owner.RigRootTransform;
			model = rifle;
			chest = CharacterUtils.Bones.GetBone(root, CharacterBone.Chest);
			spine = chest.parent;
			head = CharacterUtils.Bones.GetBone(root, CharacterBone.Head);
			neck = head.parent;
			leftArm = CharacterUtils.Bones.GetBone(root, CharacterBone.LeftUpperArm);
			rightArm = CharacterUtils.Bones.GetBone(root, CharacterBone.RightUpperArm);
		}

		public void Follow(bool ready, bool aim)
		{
			float dt = Time.deltaTime;
			weight = Mathf.MoveTowards(weight, (ready || aim) && character.Data != null ? 1f : 0f, dt / RifleTuning.LookBlendTime);
			aimWeight = Mathf.MoveTowards(aimWeight, aim ? 1f : 0f, dt / RifleTuning.AimBlendTime);
			if (weight <= 0f || character.Data == null)
			{
				pitch = yaw = headPitch = 0f;
				return;
			}
			TurnTowardCamera(dt);

			float w = Mathf.SmoothStep(0f, 1f, weight);
			Quaternion torso = Turn(yaw * RifleTuning.TorsoYawShare * w, pitch * RifleTuning.TorsoPitchShare * w);
			spine.rotation = Quaternion.Slerp(Quaternion.identity, torso, RifleTuning.SpineShare) * spine.rotation;
			chest.rotation = Quaternion.Slerp(Quaternion.identity, torso, RifleTuning.ChestShare) * chest.rotation;
			// The arms take what the torso left over, so the rifle points exactly at the target.
			Quaternion arms = Turn(yaw * w, pitch * w) * Quaternion.Inverse(torso);
			Vector3 pivot = ShoulderCenter();
			TurnAbout(leftArm.parent, pivot, arms);
			TurnAbout(rightArm.parent, pivot, arms);
			TurnAbout(neck, pivot, arms);
			TurnAbout(model, pivot, arms);
			head.rotation = Turn(0f, headPitch * w) * head.rotation;
		}

		private void TurnTowardCamera(float dt)
		{
			Vector3 look = Quaternion.Inverse(root.rotation) * character.Data.GetCameraLookAtDirection(ShoulderCenter());
			float side = Mathf.Atan2(look.x, look.z) * RAD_TO_DEG;
			float up = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * RAD_TO_DEG, -RifleTuning.LookDown, RifleTuning.LookUp);
			float front = 1f - Mathf.InverseLerp(RifleTuning.LookFadeStart, RifleTuning.LookFadeEnd, Mathf.Abs(side));
			float targetPitch = up * Mathf.Lerp((up < 0f) ? RifleTuning.ReadyDownFollow : RifleTuning.ReadyUpFollow, 1f, aimWeight);
			float targetYaw = Mathf.Clamp(side, -RifleTuning.TorsoTurn, RifleTuning.TorsoTurn) * front * Mathf.Lerp(RifleTuning.ReadyYawFollow, 1f, aimWeight);
			float k = 1f - Mathf.Exp(-dt * RifleTuning.LookSmoothing);
			pitch = Mathf.Lerp(pitch, targetPitch, k);
			yaw = Mathf.Lerp(yaw, targetYaw, k);
			headPitch = Mathf.Lerp(headPitch, Mathf.Clamp(up - targetPitch, -RifleTuning.LookHead, RifleTuning.LookHead), k);
		}

		private Vector3 ShoulderCenter()
		{
			return (leftArm.position + rightArm.position) * 0.5f;
		}

		private Quaternion Turn(float side, float up)
		{
			Quaternion body = root.rotation;
			return body * Quaternion.Euler(-up, side, 0f) * Quaternion.Inverse(body);
		}

		private static void TurnAbout(Transform t, Vector3 pivot, Quaternion turn)
		{
			t.SetPositionAndRotation(pivot + turn * (t.position - pivot), turn * t.rotation);
		}
	}
}
