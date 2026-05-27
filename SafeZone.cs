using UnityEngine;
using UnityEngine.Events;

namespace AZE.HorrorEnemy
{
    /// <summary>
    /// Attach to a GameObject with a BoxCollider (set as Trigger).
    /// When the player enters this zone, the EnemyAI is notified.
    /// The AI will ignore the player if they are beyond safeZoneIgnoreDistance.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class SafeZone : MonoBehaviour
    {
        [Header("Safe Zone")]
        [Tooltip("Tag used to identify the player.")]
        public string playerTag = "Player";

        [Header("Unity Events")]
        public UnityEvent OnPlayerEntered;
        public UnityEvent OnPlayerExited;

        [Header("Gizmo")]
        public Color gizmoColor = new Color(0f, 1f, 0.5f, 0.15f);

        private EnemyAI _enemy;

        private void Awake()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            bc.isTrigger   = true;
            _enemy         = FindFirstObjectByType<EnemyAI>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(playerTag)) return;
            _enemy?.SetPlayerInSafeZone(true);
            OnPlayerEntered?.Invoke();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(playerTag)) return;
            _enemy?.SetPlayerInSafeZone(false);
            OnPlayerExited?.Invoke();
        }

        private void OnDrawGizmos()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc == null) return;

            Gizmos.color = gizmoColor;
            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
            Gizmos.DrawCube(bc.center, bc.size);

            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.8f);
            Gizmos.DrawWireCube(bc.center, bc.size);
            Gizmos.matrix = old;
        }
    }
}
