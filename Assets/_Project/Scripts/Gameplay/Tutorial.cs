using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RecruitRush
{
    /// <summary>
    /// Freeze-frame lessons of the first levels. Each one stops the game when its moment comes, lights the target,
    /// shows the gesture and lets go as soon as the player makes it (or after a while, so nobody gets stuck).
    /// Every lesson is shown once and remembered. Only exists on levels 1–2.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        [Flags]
        public enum Lesson { Swipe = 1, Gates = 2, Crates = 4, Shockwave = 8, Barrier = 16 }

        public const string SaveKey = "rr_tutorial";
        public const int LastLevel = 2;

        const float GiveUp = 6f;
        const float ArmDelay = 0.35f;      // a finger already dragging must not skip the lesson unseen
        const float DragNeeded = 0.04f;    // of the screen width
        const float GateAhead = 14f;
        const float BarrierLead = 0.3f;    // seconds before the beam reaches the front rank

        public static Tutorial Active { get; private set; }

        /// <summary>A lesson has the game frozen and reads the touches itself.</summary>
        public bool Holding => current != null;

        PlayerSquad squad;
        GameUI ui;
        TutorialView view;
        int level;

        Lesson? current;
        float shownFor, dragged;
        float playTime, defenseTime;
        ArchView gateA, gateB;
        int side;
        Transform ringTarget;

        public static void Create(GameObject host, int level, PlayerSquad squad, GameUI ui, TutorialView view)
        {
            if (level > LastLevel) return;
            var t = host.AddComponent<Tutorial>();
            t.level = level;
            t.squad = squad;
            t.ui = ui;
            t.view = view;
            Active = t;
        }

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (current != null) Time.timeScale = 1f;
        }

        static bool Pending(Lesson l) => (PlayerPrefs.GetInt(SaveKey, 0) & (int)l) == 0;

        static void Remember(Lesson l, bool byPlayer = true)
        {
            Analytics.TutorialStep(l.ToString(), byPlayer);
            PlayerPrefs.SetInt(SaveKey, PlayerPrefs.GetInt(SaveKey, 0) | (int)l);
            PlayerPrefs.Save();
        }

        /// <summary>The first pair of march gates has appeared.</summary>
        public void OnFirstGates(ArchView a, ArchView b)
        {
            gateA = a;
            gateB = b;
        }

        /// <summary>Called every frame of a boss shockwave with the seconds left until it reaches the squad.</summary>
        public void OnShockwave(Transform ring, float secondsLeft)
        {
            var gm = GameManager.I; // the ring keeps spreading after the run is decided
            if (!gm || gm.Current != GameManager.State.Playing || ui.Paused) return;
            // The jump rolls from the front rank to the rear, so a wide squad has to take off earlier.
            float speed = Mathf.Max(1f, gm.WorldSpeed);
            if (current != null || secondsLeft > squad.Radius / speed + 0.4f || squad.Jumping || !Pending(Lesson.Shockwave)) return;
            ringTarget = ring;
            Begin(Lesson.Shockwave, TutorialView.Gesture.Tap);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || gm.Current != GameManager.State.Playing)
            {
                if (current != null) End(false);
                return;
            }
            if (ui.Paused)
            {
                view.Hide();
                return;
            }
            if (current != null) Hold();
            else Watch(gm);
        }

        void Watch(GameManager gm)
        {
            playTime += Time.deltaTime;
            if (gm.Director && !gm.Director.Marching) defenseTime += Time.deltaTime;
            Vector3 sp = squad.transform.position;

            if (level == 1)
            {
                if (playTime >= 0.8f && Pending(Lesson.Swipe)) { Begin(Lesson.Swipe, TutorialView.Gesture.SwipeBoth); return; }

                if (gateA && gateB && gateA.transform.position.z - sp.z <= GateAhead && Pending(Lesson.Gates))
                {
                    var better = Gain(gateA) >= Gain(gateB) ? gateA : gateB;
                    side = better.transform.position.x < 0f ? -1 : 1;
                    gateA = better;
                    if (sp.x * side > 3f) Remember(Lesson.Gates); // already well on that side
                    else Begin(Lesson.Gates, Swipe(side));
                    return;
                }

                if (defenseTime >= 1.2f && Pending(Lesson.Crates))
                {
                    side = 1;
                    if (sp.x > 6f) Remember(Lesson.Crates);
                    else Begin(Lesson.Crates, TutorialView.Gesture.SwipeRight);
                    return;
                }
            }

            if (level == 2 && !squad.Jumping && Pending(Lesson.Barrier))
                foreach (var b in JumpBarrier.All)
                {
                    float ahead = b.DistanceAhead;
                    if (ahead <= 0f || ahead > squad.Radius + gm.WorldSpeed * BarrierLead) continue;
                    ringTarget = b.transform;
                    Begin(Lesson.Barrier, TutorialView.Gesture.Tap);
                    return;
                }
        }

        static TutorialView.Gesture Swipe(int side) => side < 0 ? TutorialView.Gesture.SwipeLeft : TutorialView.Gesture.SwipeRight;

        int Gain(ArchView gate)
        {
            var plus = gate.GetComponentInParent<ShootableGate>();
            return plus ? plus.Value : squad.Count; // the other kind doubles the squad
        }

        void Begin(Lesson lesson, TutorialView.Gesture gesture)
        {
            current = lesson;
            shownFor = dragged = 0f;
            Time.timeScale = 0f;
            ui.Hud.HideBanner();
            view.Show(gesture);
            view.Spotlight(Target());
        }

        void Hold()
        {
            Time.timeScale = 0f;
            if (!view.gameObject.activeSelf) view.Show(Gesture()); // back from the pause card
            view.Spotlight(Target());
            // Clamped: the first frame back from the background must not use up the whole lesson.
            shownFor += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool tap = current is Lesson.Shockwave or Lesson.Barrier;
            if (shownFor >= GiveUp)
            {
                End(true, byPlayer: false);
                if (tap) squad.Jump(); // letting go without the jump would only punish
                return;
            }
            if (shownFor < ArmDelay) return;

            if (tap)
            {
                if (!SwipeInput.PressedThisFrame || OnButton()) return;
                End(true);
                squad.Jump(); // on the press: a held finger would otherwise never count as a tap
                return;
            }

            if (!SwipeInput.Pressed || SwipeInput.OverUI) return;
            float dx = SwipeInput.DeltaX01;
            if (current == Lesson.Swipe) dragged += Mathf.Abs(dx);
            else dragged = Mathf.Max(0f, dragged + dx * side);
            if (dragged < DragNeeded) return;
            // A short swipe is enough: finish the move for the player.
            if (current == Lesson.Gates) squad.SetTargetX(side * Mathf.Max(side * squad.TargetX, WorldBuilder.HalfWidth * 0.4f));
            if (current == Lesson.Crates) squad.SetTargetX(Mathf.Max(squad.TargetX, LevelDirector.RightX));
            End(true);
        }

        // SwipeInput.OverUI can still be false on the very frame a touch lands, and that press may be on PAUSE.
        static bool OnButton()
        {
            var events = EventSystem.current;
            var pointer = Pointer.current;
            if (!events || pointer == null) return false;
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = pointer.position.ReadValue() }, hits);
            return hits.Count > 0;
        }

        TutorialView.Gesture Gesture() => current switch
        {
            Lesson.Swipe => TutorialView.Gesture.SwipeBoth,
            Lesson.Gates => Swipe(side),
            Lesson.Crates => TutorialView.Gesture.SwipeRight,
            _ => TutorialView.Gesture.Tap
        };

        void End(bool remember, bool byPlayer = true)
        {
            if (remember && current != null) Remember(current.Value, byPlayer);
            current = null;
            view.Hide();
            Time.timeScale = ui.Paused ? 0f : 1f;
        }

        // ---------------- What to light ----------------

        Rect Target()
        {
            Vector3 sp = squad.transform.position;
            float r = Mathf.Max(1.2f, squad.Radius);
            switch (current)
            {
                case Lesson.Gates when gateA:
                    float half = WorldBuilder.HalfWidth * 0.5f;
                    return OnScreen(new Vector3(gateA.transform.position.x, 1.8f, gateA.transform.position.z), new Vector3(half, 1.8f, 0f));
                case Lesson.Crates:
                    return OnScreen(new Vector3(LevelDirector.RightX, 1f, LevelDirector.ExitZ + 4f), new Vector3(LevelDirector.SideWidth * 0.5f, 1f, 4f));
                case Lesson.Barrier when ringTarget:
                    return OnScreen(new Vector3(sp.x, 0.8f, (sp.z + ringTarget.position.z) * 0.5f),
                        new Vector3(r + 1.5f, 0.8f, (ringTarget.position.z - sp.z) * 0.5f + r));
                default:
                    return OnScreen(sp + Vector3.up * 0.9f, new Vector3(r + 0.4f, 0.9f, r + 0.4f));
            }
        }

        /// <summary>Screen rectangle (pixels) around a world box.</summary>
        static Rect OnScreen(Vector3 center, Vector3 half)
        {
            var cam = Camera.main;
            Vector2 min = new(float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                var corner = center + Vector3.Scale(half, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                Vector2 p = cam.WorldToScreenPoint(corner);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
