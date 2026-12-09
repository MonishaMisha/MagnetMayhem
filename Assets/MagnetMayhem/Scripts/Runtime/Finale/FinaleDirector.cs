using System;
using System.Collections;
using System.Collections.Generic;
using MagnetMayhem.Config;
using MagnetMayhem.Core;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Finale
{
    public interface IFinale
    {
        void Play(Action onComplete);
    }

    // Runs on game time, so it pauses with the ad.
    public sealed class FinaleDirector : IFinale
    {
        private const float RobotX = -0.9f;
        private const float StepDistance = 1.3f;

        private readonly ICoroutineRunner _runner;
        private readonly IEventBus _events;
        private readonly WorldLayout _layout;
        private readonly Robot _robot;
        private readonly Monster _monster;
        private readonly Crusher _crusher;
        private readonly Transform[] _sinking;
        private readonly Transform[] _rising;
        private readonly List<Vector3> _cloud = new List<Vector3>();

        public FinaleDirector(ICoroutineRunner runner, IEventBus events, WorldLayout layout, Robot robot,
            Monster monster, Crusher crusher, Transform[] sinkingProps, Transform[] risingProps)
        {
            _runner = runner;
            _events = events;
            _layout = layout;
            _robot = robot;
            _monster = monster;
            _crusher = crusher;
            _sinking = sinkingProps;
            _rising = risingProps;
        }

        public void Play(Action onComplete) => _runner.Run(Sequence(onComplete));

        private void Beat(FinaleBeatKind kind, Vector3 position) =>
            _events.Publish(new FinaleBeat { Kind = kind, Position = position });

        private static IEnumerator Animate(float duration, Action<float> step)
        {
            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                step(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            step(1f);
        }

        private static IEnumerator Wait(float seconds) => Animate(seconds, _ => { });

        private IEnumerator Sequence(Action onComplete)
        {
            var mouth = _crusher.Mouth;
            var parts = _robot.Parts;

            // 1. The crusher rumbles.
            Beat(FinaleBeatKind.Rumble, mouth);
            yield return Wait(0.55f);

            // 2. Parts burst out while the factory props move out of shot.
            _robot.Root.gameObject.SetActive(true);
            _robot.Root.position = new Vector3(RobotX, _layout.FloorY, 0f);
            _cloud.Clear();
            foreach (var part in parts)
            {
                part.Transform.gameObject.SetActive(true);
                part.Transform.SetParent(null, true);
                part.Transform.position = mouth;
                part.Transform.rotation = UnityEngine.Random.rotation;
                part.Transform.localScale = Vector3.one * 0.25f;
                var offset = UnityEngine.Random.insideUnitCircle;
                _cloud.Add(new Vector3(RobotX + 0.6f + offset.x * 2.0f, 1.4f + offset.y * 1.5f, -1f));
            }

            Beat(FinaleBeatKind.PartsBurst, mouth);
            var sinkingStart = Positions(_sinking);
            var risingStart = Positions(_rising);
            yield return Animate(0.75f, t =>
            {
                var e = Ease.OutCubic(t);
                for (var i = 0; i < parts.Count; i++)
                {
                    var p = Vector3.Lerp(mouth, _cloud[i], e);
                    p.y += Mathf.Sin(t * Mathf.PI) * 1.2f;
                    parts[i].Transform.position = p;
                    parts[i].Transform.rotation *= Quaternion.Euler(0f, 300f * Time.deltaTime, 200f * Time.deltaTime);
                }

                var slide = Ease.InQuad(t);
                for (var i = 0; i < _sinking.Length; i++) _sinking[i].position = sinkingStart[i] + Vector3.down * (7f * slide);
                for (var i = 0; i < _rising.Length; i++) _rising[i].position = risingStart[i] + Vector3.up * (9f * slide);
            });

            // 3. Assemble: each part arcs into its slot.
            const float stagger = 0.045f, flight = 0.38f;
            var snapped = new bool[parts.Count];
            var starts = new Vector3[parts.Count];
            var startRotations = new Quaternion[parts.Count];
            for (var i = 0; i < parts.Count; i++)
            {
                starts[i] = parts[i].Transform.position;
                startRotations[i] = parts[i].Transform.rotation;
            }

            yield return Animate(parts.Count * stagger + flight, t =>
            {
                var elapsed = t * (parts.Count * stagger + flight);
                for (var i = 0; i < parts.Count; i++)
                {
                    if (snapped[i]) continue;
                    var part = parts[i];
                    var local = Mathf.Clamp01((elapsed - i * stagger) / flight);
                    if (local <= 0f) continue;
                    var target = part.Bone.TransformPoint(part.LocalPosition);
                    var e = Ease.InOutQuad(local);
                    var control = (starts[i] + target) * 0.5f + Vector3.up * 1.2f;
                    part.Transform.position = Bezier(starts[i], control, target, e);
                    part.Transform.rotation = Quaternion.Slerp(startRotations[i], part.Bone.rotation, e);
                    part.Transform.localScale = Vector3.Lerp(Vector3.one * 0.25f, part.Size, e);
                    if (local < 1f) continue;
                    snapped[i] = true;
                    part.Transform.SetParent(part.Bone, false);
                    part.Transform.localPosition = part.LocalPosition;
                    part.Transform.localRotation = Quaternion.identity;
                    part.Transform.localScale = part.Size;
                    Beat(FinaleBeatKind.PartSnap, target);
                }
            });

            // 4. Power up and flex.
            _robot.SetEyes(true);
            Beat(FinaleBeatKind.PowerUp, _robot.Head.position);
            yield return Animate(0.45f, t =>
            {
                var e = Ease.OutBack(t);
                _robot.ArmLeft.localRotation = Quaternion.Euler(0f, 0f, -150f * e);
                _robot.ArmRight.localRotation = Quaternion.Euler(0f, 0f, 150f * e);
                _robot.Root.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.06f);
            });
            yield return Wait(0.25f);
            yield return Animate(0.3f, t =>
            {
                var e = Ease.InOutQuad(t);
                _robot.ArmLeft.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-150f, -15f, e));
                _robot.ArmRight.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(150f, 15f, e));
            });

            // 5. Monster hops in and roars.
            var footX = RobotX + _robot.RightFootOffsetX + StepDistance;
            _monster.Root.gameObject.SetActive(true);
            _monster.Root.localScale = Vector3.one;
            var from = new Vector3(5.5f, _layout.FloorY, 0f);
            var to = new Vector3(footX, _layout.FloorY, 0f);
            const int hops = 3;
            for (var h = 0; h < hops; h++)
            {
                var a = Vector3.Lerp(from, to, h / (float)hops);
                var b = Vector3.Lerp(from, to, (h + 1) / (float)hops);
                yield return Animate(0.32f, t =>
                {
                    var p = Vector3.Lerp(a, b, t);
                    p.y += Mathf.Sin(t * Mathf.PI) * 0.7f;
                    _monster.Root.position = p;
                    _monster.Body.localScale = new Vector3(1f, 1f + Mathf.Sin(t * Mathf.PI) * 0.12f, 1f);
                });
                Beat(FinaleBeatKind.MonsterHop, b);
            }

            Beat(FinaleBeatKind.MonsterRoar, to);
            yield return Animate(0.6f, t =>
            {
                var wobble = Mathf.Sin(t * Mathf.PI * 8f) * 0.08f * (1f - t);
                _monster.Body.localScale = new Vector3(1f + wobble, 1f - wobble, 1f);
            });

            // 6. Lift the leg and step over the monster...
            var legBase = _robot.LegRight.localPosition;
            var rootStart = _robot.Root.position;
            yield return Animate(0.5f, t =>
            {
                var e = Ease.OutQuad(t);
                _robot.LegRight.localPosition = legBase + Vector3.up * (1.9f * e);
                _robot.Torso.localRotation = Quaternion.Euler(0f, 0f, 6f * e);
                _robot.Root.position = rootStart + Vector3.right * (StepDistance * Ease.InOutQuad(t));
                _monster.Body.localScale = new Vector3(1f, 1f - e * 0.1f, 1f);
            });
            yield return Wait(0.12f);

            // 7. ...STOMP!
            yield return Animate(0.12f, t =>
            {
                _robot.LegRight.localPosition = legBase + Vector3.up * (1.9f * (1f - Ease.InCubic(t)));
                var squash = Mathf.Clamp01((t - 0.4f) / 0.6f);
                _monster.Body.localScale = new Vector3(1f + squash * 0.8f, Mathf.Lerp(1f, 0.15f, squash),
                    1f + squash * 0.5f);
            });
            _robot.Torso.localRotation = Quaternion.identity;
            Beat(FinaleBeatKind.Stomp, to);
            yield return Wait(0.6f);

            // 8. Victory pose.
            Beat(FinaleBeatKind.Victory, _robot.Head.position);
            yield return Animate(0.4f, t =>
            {
                var e = Ease.OutBack(t);
                _robot.ArmLeft.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-15f, -160f, e));
                _robot.ArmRight.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(15f, 160f, e));
            });
            yield return Wait(0.9f);
            onComplete?.Invoke();
        }

        private static Vector3[] Positions(Transform[] transforms)
        {
            var result = new Vector3[transforms.Length];
            for (var i = 0; i < transforms.Length; i++) result[i] = transforms[i].position;
            return result;
        }

        private static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            var u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }
    }
}
