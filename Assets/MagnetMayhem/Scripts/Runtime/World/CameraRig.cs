using MagnetMayhem.Config;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.World
{
    // Keeps the whole design area visible at any aspect ratio.
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour, ITickable
    {
        [SerializeField] private Camera _camera;
        [Tooltip("How far back from the focus point the camera sits.")]
        [SerializeField] private float _distance = 30f;

        private WorldLayout _layout;

        public Camera Camera => _camera;
        public float Zoom { get; set; } = 1f;
        public Vector3 ShakeOffset { get; set; }
        public Vector3 FocusOffset { get; set; }

        public void Init(WorldLayout layout)
        {
            _layout = layout;
            transform.rotation = Quaternion.Euler(_layout.CameraPitch, 0f, 0f);
            Tick(0f);
        }

        public void Tick(float deltaTime)
        {
            var aspect = Mathf.Max(0.1f, _camera.aspect);
            var size = Mathf.Max(_layout.DesignSize.y * 0.5f, _layout.DesignSize.x * 0.5f / aspect);
            _camera.orthographicSize = size * Zoom;
            var focus = _layout.CameraFocus + FocusOffset;
            transform.position = focus - transform.forward * _distance + ShakeOffset;
        }

        public float ScreenToWorldX(Vector2 screen) =>
            _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, _distance)).x;

        private void Reset() => _camera = GetComponent<Camera>();
    }
}
