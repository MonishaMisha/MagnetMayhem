using UnityEngine;

namespace MagnetMayhem.Finale
{
    public sealed class Monster : MonoBehaviour
    {
        [SerializeField] private Transform _body;

        public Transform Root => transform;
        public Transform Body => _body;

        public void Init() => gameObject.SetActive(false);
    }
}
