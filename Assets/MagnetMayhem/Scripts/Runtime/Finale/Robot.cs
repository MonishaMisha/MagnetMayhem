using System.Collections.Generic;
using UnityEngine;

namespace MagnetMayhem.Finale
{
    // The prefab is authored assembled. Init remembers where each part goes and hides it
    // until the finale flies it in.
    public sealed class Robot : MonoBehaviour
    {
        public sealed class Part
        {
            public Transform Transform;
            public Transform Bone;
            public Vector3 LocalPosition;
            public Vector3 Size;
        }

        [Header("Bones")]
        [SerializeField] private Transform _torso;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _legLeft;
        [SerializeField] private Transform _legRight;
        [SerializeField] private Transform _armLeft;
        [SerializeField] private Transform _armRight;

        [Header("Parts")]
        [Tooltip("Assembled in this order. Each part must be a direct child of its bone, unrotated.")]
        [SerializeField] private Transform[] _parts;
        [SerializeField] private GameObject[] _eyes;
        [Tooltip("Horizontal offset of the right foot from the robot's pivot.")]
        [SerializeField] private float _rightFootOffsetX = 0.55f;

        private readonly List<Part> _slots = new List<Part>();

        public Transform Root => transform;
        public Transform Torso => _torso;
        public Transform Head => _head;
        public Transform LegLeft => _legLeft;
        public Transform LegRight => _legRight;
        public Transform ArmLeft => _armLeft;
        public Transform ArmRight => _armRight;
        public IReadOnlyList<Part> Parts => _slots;
        public float RightFootOffsetX => _rightFootOffsetX;

        public void Init(Vector3 groundPosition)
        {
            transform.position = groundPosition;
            _slots.Clear();
            foreach (var part in _parts)
            {
                _slots.Add(new Part
                {
                    Transform = part,
                    Bone = part.parent,
                    LocalPosition = part.localPosition,
                    Size = part.localScale
                });
                part.gameObject.SetActive(false);
            }

            SetEyes(false);
            gameObject.SetActive(false);
        }

        public void SetEyes(bool on)
        {
            foreach (var eye in _eyes) eye.SetActive(on);
        }
    }
}
