using MagnetMayhem.Config;
using MagnetMayhem.Core;
using MagnetMayhem.Rendering;
using UnityEngine;

namespace MagnetMayhem.World
{
    public sealed class Crusher : MonoBehaviour, ITickable
    {
        [SerializeField] private Transform _body;
        [Tooltip("Left roller first: it spins the opposite way to the right one.")]
        [SerializeField] private Transform[] _rollers;
        [SerializeField] private Label _label;
        [SerializeField] private SpriteRenderer _hint;
        [SerializeField] private float _idleSpinSpeed = 90f;
        [SerializeField] private Color _labelHighlight = new Color32(255, 206, 46, 255);

        private WorldLayout _layout;
        private float _kick;
        private float _time;

        public Transform Root => transform;
        public Vector3 Mouth => new Vector3(_layout.CrusherX, _layout.CrusherMouthY, 0f) + transform.position;
        public bool HintVisible { get; set; }

        public void Init(WorldLayout layout)
        {
            _layout = layout;
            _hint.gameObject.SetActive(false);
        }

        public bool IsOver(float worldX) => _layout.OverCrusher(worldX - transform.position.x);

        public void Kick(float amount = 1f) => _kick = Mathf.Min(1.5f, _kick + amount);

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _kick = Mathf.Max(0f, _kick - deltaTime * 3f);
            var spin = (_idleSpinSpeed + _kick * 900f) * deltaTime;
            for (var i = 0; i < _rollers.Length; i++)
                _rollers[i].localRotation *= Quaternion.Euler(0f, 0f, (i & 1) == 0 ? -spin : spin);
            var shake = _kick * 0.04f;
            _body.localPosition = new Vector3(Mathf.Sin(_time * 70f) * shake, Mathf.Cos(_time * 55f) * shake, 0f);

            _hint.gameObject.SetActive(HintVisible);
            if (!HintVisible)
            {
                _label.Color = Color.white;
                return;
            }

            var bob = Mathf.Abs(Mathf.Sin(_time * 6f)) * 0.25f;
            _hint.transform.localPosition = new Vector3(_layout.CrusherX, _layout.CrusherMouthY + 0.95f + bob, -1f);
            var pulse = 0.85f + Mathf.Sin(_time * 12f) * 0.15f;
            _hint.transform.localScale = Vector3.one * 0.6f * pulse;
            _label.Color = Color.Lerp(Color.white, _labelHighlight, Mathf.Sin(_time * 10f) * 0.5f + 0.5f);
        }
    }
}
