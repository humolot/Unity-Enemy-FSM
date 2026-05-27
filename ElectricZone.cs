using UnityEngine;
using UnityEngine.Events;

namespace AZE.HorrorEnemy
{
    /// <summary>
    /// Place on any electrified area / trap.
    /// When the enemy walks through it, ApplyElectricDamage is called.
    /// Melee and bullets are ignored — only this can disable the enemy.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ElectricZone : MonoBehaviour
    {
        [Header("Electric Zone")]
        [Tooltip("How often (seconds) the zone can re-trigger on the same enemy.")]
        [Range(0.1f, 10f)] public float retriggerCooldown = 2f;
        [Tooltip("Visual effect played on trigger (optional).")]
        public ParticleSystem electricEffect;
        [Tooltip("Audio clip played on trigger (optional).")]
        public AudioClip electricSFX;

        [Header("Unity Events")]
        public UnityEvent OnEnemyElectrified;

        private AudioSource _audio;
        private float       _cooldownTimer;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            _audio = GetComponent<AudioSource>();
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_cooldownTimer > 0f) return;

            EnemyAI enemy = other.GetComponentInParent<EnemyAI>();
            if (enemy == null) return;

            _cooldownTimer = retriggerCooldown;
            enemy.ApplyElectricDamage();

            if (electricEffect != null) electricEffect.Play();
            if (electricSFX != null && _audio != null) _audio.PlayOneShot(electricSFX);

            OnEnemyElectrified?.Invoke();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.25f);
            Collider col = GetComponent<Collider>();
            if (col is BoxCollider bc)
            {
                Matrix4x4 old = Gizmos.matrix;
                Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
                Gizmos.DrawCube(bc.center, bc.size);
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(bc.center, bc.size);
                Gizmos.matrix = old;
            }
            else
            {
                Gizmos.DrawWireSphere(transform.position, 1f);
            }
        }
    }
}
