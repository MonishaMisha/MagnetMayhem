using MagnetMayhem.Gameplay;
using UnityEngine;

namespace MagnetMayhem.Core
{
    public struct MagnetToggled { public bool On; }

    public struct ItemCaught { public Vector3 Position; public ItemKind Kind; }

    public struct HazardHit { public Vector3 Position; public ItemKind Kind; public int LostCount; }

    public struct ClumpReleased { public Vector3 Position; public int Count; public bool OverCrusher; }

    public struct PartBanked { public Vector3 Position; public int Total; public int Target; }

    public struct AttemptStarted { public int Attempt; }

    public struct AttemptFailed { public bool CanRetry; }

    public struct UiClicked { }

    public enum FinaleBeatKind { Rumble, PartsBurst, PartSnap, PowerUp, MonsterHop, MonsterRoar, Stomp, Victory }

    public struct FinaleBeat { public FinaleBeatKind Kind; public Vector3 Position; }

    public struct EndCardShown { public bool Won; }
}
