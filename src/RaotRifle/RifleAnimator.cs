// this mod is made by EfendiRe
using System.Collections.Generic;
using System.Linq;
using AoTGameEngine.Character;
using Player;
using Player.DataContainers;
using Player.StateMachineBehaviours;
using UnityEngine;

namespace RaotRifle
{
	// Thunder Spear states in use: Spear Poise Left = draw, Both = ready, Right = aim; ThunderSpear Left = put away, Right = shot.
	internal sealed partial class RifleAnimator
	{
		private const int SIDE_LEFT = 1;

		private const int SIDE_AIM = 2;

		private const int SIDE_READY = 3;

		private const float NEVER = -100f;

		private static readonly int StateDraw = Animator.StringToHash("Spear Poise Left");

		private static readonly int StateAim = Animator.StringToHash("Spear Poise Right");

		private static readonly int StateHolster = Animator.StringToHash("ThunderSpear Left");

		private static readonly int TagPoise = Animator.StringToHash("AttackPrime");

		private static readonly int TagRelease = Animator.StringToHash("AttackRelease");

		private static readonly HashSet<int> ReloadTags = Hashes("ReloadLeft", "ReloadRight", "ReloadBoth");

		private static readonly HashSet<int> MoveTags = Hashes("GasBurst", "Dodge", "Slide", "Landing");

		private static readonly HashSet<int> DodgeOrLandingTags = Hashes("Dodge", "Landing");

		private static readonly HashSet<int> InHandTags = Hashes("Idle", "Run", "IdleOrRunTransition", "Jump", "Airborne", "GasBurst", "Dodge", "Slide", "Landing");

		private readonly Animator animator;

		private bool inHand;

		private bool inHandController;

		private bool wasReady;

		private bool holsterPending;

		private bool poiseRequested;

		private bool shotRequested;

		private float shotHandled = NEVER;

		private bool wasReleased;

		private float releasedAt;

		private float drawRequested = NEVER;

		private float holsterRequested = NEVER;

		public RifleAnimator(CharacterObject character)
		{
			animator = character.Animator;
			var controller = animator.runtimeAnimatorController;
			if (controller != null && controller.Pointer == RifleAnim.InHandController.Pointer)
			{
				animator.runtimeAnimatorController = RifleAnim.SlungController;
			}
			RebindKeepingLocks();
		}

		public bool Aiming { get; private set; }

		public bool AwaitingServer { get; private set; }

		public float LastShotTime { get; private set; } = NEVER;

		public bool BoltMoves => shotRequested || (!ShotFinished() && !InState(StateHolster));

		public bool Reloading => InAny(ReloadTags);

		public bool ShowsAim => IsAim(Target);

		public bool ShowsReady => Target.tagHash == TagPoise && Target.shortNameHash != StateDraw;

		public bool ReadyToFire
		{
			get
			{
				if (!inHand || !InState(StateDraw))
				{
					return inHand;
				}
				return Current.shortNameHash == StateDraw && Current.normalizedTime > RifleTuning.DrawEndsAt;
			}
		}

		private AnimatorStateInfo Current => animator.GetCurrentAnimatorStateInfo(0);

		private AnimatorStateInfo Next => animator.GetNextAnimatorStateInfo(0);

		private bool Blending => animator.IsInTransition(0);

		private AnimatorStateInfo Target => Blending ? Next : Current;

		private static HashSet<int> Hashes(params string[] names)
		{
			return new HashSet<int>(names.Select(Animator.StringToHash));
		}

		private static bool IsAim(AnimatorStateInfo state)
		{
			return state.shortNameHash == StateAim || (state.tagHash == TagRelease && state.shortNameHash != StateHolster);
		}

		private bool InState(int state)
		{
			return Current.shortNameHash == state || (Blending && Next.shortNameHash == state);
		}

		private bool InTag(int tag)
		{
			return Current.tagHash == tag || (Blending && Next.tagHash == tag);
		}

		private bool InAny(HashSet<int> tags)
		{
			return tags.Contains(Current.tagHash) || (Blending && tags.Contains(Next.tagHash));
		}

		private bool ShotFinished()
		{
			AnimatorStateInfo state = Target;
			return state.tagHash != TagRelease || state.normalizedTime >= RifleTuning.ShotDoneAt;
		}

		public float HeldWeight()
		{
			float current = HoldsRifle(Current.tagHash) ? 1f : 0f;
			if (!Blending)
			{
				return current;
			}
			float next = HoldsRifle(Next.tagHash) ? 1f : 0f;
			return Mathf.Lerp(current, next, Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime));
		}

		private bool HoldsRifle(int tag)
		{
			return tag == TagPoise || tag == TagRelease || ReloadTags.Contains(tag) || (inHandController && InHandTags.Contains(tag));
		}

		public void OnShot()
		{
			LastShotTime = Time.time;
		}

		public void Drive(PlayerStateData state, bool doubleHooked)
		{
			float now = Time.time;
			bool ready = Rifle.InHands(state);
			bool bursting = state.BurstState != BurstState.None;
			bool lowered = wasReady && !ready;
			wasReady = ready;
			bool canHolster = !doubleHooked && !state.IsRagdolling && !state.IsEmoting && !state.IsReloading;
			animator.SetInteger(PlayerAnimation.Params.weaponType, (int)WeaponType.Spear);
			UpdateAwaitingServer(state.AttackPhase == AttackPhase.Release, now);

			AnimatorStateInfo current = Current;
			bool inPoise = InTag(TagPoise);
			bool inDraw = InState(StateDraw);
			bool inHolster = InState(StateHolster);
			bool inShot = InTag(TagRelease) && !inHolster;
			bool inReload = Reloading;
			bool drawing = inDraw && current.shortNameHash == StateDraw;
			bool moving = bursting || state.IsDodging || state.IsSliding || InAny(MoveTags);
			holsterPending = !ready && canHolster && (holsterPending || (lowered && inHand && !inDraw));
			drawRequested = inDraw ? NEVER : drawRequested;
			holsterRequested = inHolster ? NEVER : holsterRequested;

			if ((inPoise && !inDraw) || (drawing && current.normalizedTime > RifleTuning.InHandAt) || inShot || inReload)
			{
				inHand = true;
			}
			if (inHolster || (!ready && !holsterPending && !inPoise && !inShot && !inReload))
			{
				inHand = false;
			}
			UseController((ready || holsterPending) && inHand);

			if ((state.IsDodging || state.IsSliding) && !shotRequested)
			{
				animator.SetInteger(PlayerAnimation.Params.attackPhase, 0);
				poiseRequested = false;
				drawRequested = holsterRequested = NEVER;
				ClearTrigger();
				return;
			}

			if (UpdateShot(now, inShot))
			{
				return;
			}

			Aiming = AwaitingServer || state.IsChargingAttack || now - LastShotTime < RifleTuning.AimAfterShot;
			int side = Aiming ? SIDE_AIM : SIDE_READY;
			if (inDraw)
			{
				side = (drawing && current.normalizedTime > (Aiming ? RifleTuning.DrawEndsAtAiming : RifleTuning.DrawEndsAt)) ? SIDE_READY : SIDE_LEFT;
			}

			if (ready)
			{
				holsterRequested = NEVER;
				bool blocked = bursting || inPoise || inReload || InAny(DodgeOrLandingTags) || (inShot && !ShotFinished());
				if (!blocked && !poiseRequested)
				{
					animator.SetTrigger(PlayerAnimation.Params.doCombat);
					drawRequested = inHand ? NEVER : now;
				}
				poiseRequested = !blocked;
				animator.SetInteger(PlayerAnimation.Params.attackSide, IsRecent(drawRequested, now) ? SIDE_LEFT : side);
				return;
			}

			poiseRequested = false;
			drawRequested = NEVER;
			if (holsterPending && !bursting && (inPoise || !moving))
			{
				holsterPending = false;
				holsterRequested = now;
				inHand = false;
				animator.SetTrigger(PlayerAnimation.Params.doCombat);
			}
			if (canHolster && !bursting && IsRecent(holsterRequested, now))
			{
				Enter(AttackPhase.Release, SIDE_LEFT);
				return;
			}
			holsterRequested = NEVER;
			animator.SetInteger(PlayerAnimation.Params.attackSide, side);
			ClearTrigger();
		}

		// The game's release phase outlasts the clip and would play it twice, so only UpdateShot enters the shot state.
		private void UpdateAwaitingServer(bool released, float now)
		{
			if (released && !wasReleased)
			{
				releasedAt = now;
			}
			wasReleased = released;
			AwaitingServer = released && LastShotTime < releasedAt;
			if (released)
			{
				animator.SetInteger(PlayerAnimation.Params.attackPhase, (int)AttackPhase.Poise);
			}
		}

		private bool UpdateShot(float now, bool inShot)
		{
			if (!shotRequested && LastShotTime > shotHandled && IsRecent(LastShotTime, now))
			{
				shotRequested = true;
				drawRequested = holsterRequested = NEVER;
				animator.SetTrigger(PlayerAnimation.Params.doCombat);
			}
			if (!shotRequested)
			{
				return false;
			}
			if (inShot || !IsRecent(LastShotTime, now))
			{
				shotRequested = false;
				shotHandled = LastShotTime;
				return false;
			}
			Enter(AttackPhase.Release, SIDE_AIM);
			return true;
		}

		private static bool IsRecent(float requestedAt, float now)
		{
			return now - requestedAt < RifleTuning.EnterTimeout;
		}

		private void Enter(AttackPhase phase, int side)
		{
			animator.SetInteger(PlayerAnimation.Params.attackPhase, (int)phase);
			animator.SetInteger(PlayerAnimation.Params.attackSide, side);
		}

		private void ClearTrigger()
		{
			if (animator.GetBool(PlayerAnimation.Params.doCombat))
			{
				animator.ResetTrigger(PlayerAnimation.Params.doCombat);
			}
		}

		private void UseController(bool hand)
		{
			if (hand == inHandController || (!hand && EnteringHolster()) || InAny(MoveTags))
			{
				return;
			}
			animator.runtimeAnimatorController = hand ? RifleAnim.InHandController : RifleAnim.SlungController;
			animator.Update(0f);
			inHandController = hand;
		}

		private bool EnteringHolster()
		{
			return IsRecent(holsterRequested, Time.time) || (InState(StateHolster) && Current.shortNameHash != StateHolster);
		}

		// Rebind drops the lock callbacks, and the game sets them only once per player.
		private void RebindKeepingLocks()
		{
			var move = animator.GetBehaviours<SmbPlayerAnimationLock>().Select(b => b.callback).FirstOrDefault(c => c != null);
			var interact = animator.GetBehaviours<SmbPlayerInteractionLock>().Select(b => b.callback).FirstOrDefault(c => c != null);
			animator.Rebind();
			foreach (var b in animator.GetBehaviours<SmbPlayerAnimationLock>())
			{
				b.callback = move;
			}
			foreach (var b in animator.GetBehaviours<SmbPlayerInteractionLock>())
			{
				b.callback = interact;
			}
		}
	}
}
