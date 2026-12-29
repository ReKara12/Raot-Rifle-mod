// this mod is made by EfendiRe
using AoTGameEngine.Character;
using AoTGameEngine.Input;
using AoTGameEngine.Utils;
using UnityEngine;

namespace RaotRifle
{
	// Flash at the muzzle of a player who zooms, for everyone else.
	internal sealed class RifleGlint
	{
		// Drawn close to the viewer, or the ground would cut it.
		private const float DRAW_DISTANCE = 6f;

		private readonly CharacterObject character;

		private readonly SpriteRenderer renderer;

		private float zoom;

		// Not a child of the rifle: the game still bends the body after LateUpdate.
		public RifleGlint(CharacterObject owner)
		{
			character = owner;
			renderer = new GameObject("RifleGlint").AddComponent<SpriteRenderer>();
			renderer.transform.SetParent(owner.transform, false);
			renderer.sprite = RifleAssets.Glint;
			renderer.enabled = false;
		}

		public void Destroy()
		{
			if (renderer != null)
			{
				Object.Destroy(renderer.gameObject);
			}
		}

		public void Hide()
		{
			renderer.enabled = false;
		}

		public void Tick(Vector3 muzzle)
		{
			zoom = Mathf.MoveTowards(zoom, IsZooming() ? 1f : 0f, Time.deltaTime / RifleTuning.GlintZoomTime);
			Camera camera = RifleVisuals.FindCamera();
			if (zoom <= 0f || camera == null)
			{
				Hide();
				return;
			}
			Vector3 viewer = camera.transform.position;
			Vector3 toMuzzle = muzzle - viewer;
			float distance = toMuzzle.magnitude;
			renderer.enabled = !Physics.Linecast(viewer, muzzle, LayerUtils.BulletBlocker);
			float share = Mathf.Min(0.9f, DRAW_DISTANCE / distance);
			renderer.transform.SetPositionAndRotation(viewer + toMuzzle * share, camera.transform.rotation);
			renderer.transform.localScale = Vector3.one * (Mathf.Max(RifleTuning.GlintMinSize, distance * RifleTuning.GlintScreenSize) * share / renderer.sprite.bounds.size.x);
			Color color = RifleTuning.GlintColor;
			color.a = zoom * Brightness(muzzle, -toMuzzle / distance);
			renderer.color = color;
		}

		private bool IsZooming()
		{
			if (!RifleTuning.GlintEnabled || character.Data == null || (Rifle.IsMine(character) && !RifleTuning.ShowOwnGlint))
			{
				return false;
			}
			return Rifle.InHands(character.Data.StateData) && character.Data.InputData.GetButtonHold(Button.RightAction);
		}

		private float Brightness(Vector3 muzzle, Vector3 toViewer)
		{
			if (Rifle.IsMine(character))
			{
				return 1f;
			}
			float facing = Vector3.Dot(character.Data.GetCameraLookAtDirection(muzzle), toViewer);
			return (facing <= 0f) ? 0f : Mathf.Lerp(RifleTuning.GlintSideIntensity, 1f, Mathf.InverseLerp(RifleTuning.GlintFacingStart, 1f, facing));
		}
	}
}
