using System;
using UnityEngine;

namespace MagnetMayhem.Config
{
    [Serializable]
    public sealed class GameConfig
    {
        public GameplaySettings Gameplay = new GameplaySettings();
        public SpawnSettings Spawn = new SpawnSettings();
        public StoreSettings Store = new StoreSettings();
    }

    [Serializable]
    public sealed class GameplaySettings
    {
        [Tooltip("Seconds per attempt before it counts as a fail.")]
        public float AttemptDuration = 35f;
        [Tooltip("Extra attempts after the first fail.")]
        public int Retries = 1;
        [Tooltip("Banked parts needed to build the robot (tuned for ~20 s of decent play).")]
        public int PartsToBuildRobot = 34;
        [Range(0f, 1f)] public float HazardKnockFraction = 0.3f;
        public float MagnetRange = 0.95f;
        public float MagnetFollowSpeed = 9f;
        public float PullStartSpeed = 2f;
        public float PullAcceleration = 24f;
        public float BeltSpeed = 1.4f;
        public float Gravity = 16f;
    }

    [Serializable]
    public sealed class SpawnSettings
    {
        public float Interval = 0.3f;
        public float Jitter = 0.07f;
        public float ScrapWeight = 0.85f;
        public float BombWeight = 0.08f;
        public float GlassWeight = 0.07f;
        [Tooltip("Only scrap spawns during the first seconds of an attempt.")]
        public float SafeIntroSeconds = 2.5f;
    }

    [Serializable]
    public sealed class StoreSettings
    {
        public string IosUrl = "https://apps.apple.com/app/id0000000000";
        public string AndroidUrl = "https://play.google.com/store/apps/details?id=com.example.magnetmayhem";
    }

    public sealed class WorldLayout
    {
        public readonly Vector2 DesignSize = new Vector2(6.4f, 10.8f);
        public readonly Vector3 CameraFocus = new Vector3(0f, 0.25f, 0f);
        public readonly float CameraPitch = 9f;

        public readonly float FloorY = -2.9f;
        public readonly float BeltTopY = -1.55f;
        public readonly float BeltStartX = -3.9f;
        public readonly float BeltEndX = 0.85f;
        public readonly float BeltHalfDepth = 0.55f;

        public readonly float CrusherX = 2.12f;
        public readonly float CrusherHalfWidth = 0.85f;
        public readonly float CrusherMouthY = -1.0f;

        public readonly float RailY = 3.2f;
        public readonly float MagnetY = 0.95f;
        public readonly float MagnetMinX = -2.7f;
        public readonly float MagnetMaxX = 2.7f;

        public readonly float KillY = -4.5f;

        public bool OverBelt(float x) => x >= BeltStartX - 1f && x <= BeltEndX;
        public bool OverCrusher(float x) => Mathf.Abs(x - CrusherX) <= CrusherHalfWidth;
    }
}
