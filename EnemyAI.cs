using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using AZE.HorrorInventory;

namespace AZE.HorrorEnemy
{
	public enum EnemyState
	{
		Disabled,
		Patrolling,
		Investigating,
		Chasing,
		Attacking,
		Stunned,
		Recovering
	}

	[RequireComponent(typeof(NavMeshAgent))]
	[RequireComponent(typeof(Animator))]
	[RequireComponent(typeof(AudioSource))]
	public class EnemyAI : MonoBehaviour
	{
		// ----------------------------------------------------------------
		//  Inspector — Detection
		// ----------------------------------------------------------------
		[Header("Detection — Line of Sight")]
		[Range(1f, 50f)]   public float sightRange   = 15f;
		[Range(10f, 360f)] public float sightAngle   = 110f;
		[Range(1f, 30f)]   public float hearingRange = 8f;
		public LayerMask obstructionMask;
		public LayerMask playerMask;
		public Vector3   eyeOffset = new Vector3(0f, 1.6f, 0f);

		// ----------------------------------------------------------------
		//  Inspector — Movement
		// ----------------------------------------------------------------
		[Header("Movement")]
		[Range(0.5f, 5f)]  public float patrolSpeed      = 1.4f;
		[Range(1f,   10f)] public float chaseSpeed       = 4f;
		[Range(0.5f, 5f)]  public float investigateSpeed = 2f;

		// ----------------------------------------------------------------
		//  Inspector — Combat
		// ----------------------------------------------------------------
		[Header("Combat")]
		[Range(0.5f, 5f)]   public float attackRange    = 1.8f;
		[Range(0.1f, 5f)]   public float attackCooldown = 2f;
		[Range(1f,   200f)] public float damageAmount   = 50f;

		// ----------------------------------------------------------------
		//  Inspector — Enemy Health
		// ----------------------------------------------------------------
		[Header("Enemy Health")]
		[Tooltip("Total health. Reduced only by electric damage.")]
		[Range(1f, 500f)] public float maxHealth     = 100f;
		[Tooltip("Damage applied each time ApplyElectricDamage is called.")]
		[Range(1f, 200f)] public float electricDamagePerHit = 50f;

		// Current health — visible in Inspector during Play Mode
		[SerializeField, Range(0f, 500f)]
		private float _currentHealth;

		// ----------------------------------------------------------------
		//  Inspector — Safe Zone
		// ----------------------------------------------------------------
		[Header("Safe Zone")]
		[Range(0f, 20f)] public float safeZoneIgnoreDistance = 5f;

		// ----------------------------------------------------------------
		//  Inspector — Respawn & Recovery
		// ----------------------------------------------------------------
		[Header("Respawn & Recovery")]
		[Range(10f, 600f)] public float respawnCooldown         = 120f;
		[Range(1f,  300f)] public float recoverDuration         = 6f;
		[Range(5f,  40f)]  public float respawnMinDistFromPlayer = 15f;
		[Tooltip("Minimum distance from the player for the enemy to disappear/teleport. Below that distance, the enemy becomes visible.")]
		[Range(10f, 60f)]  public float minDisappearDistance    = 25f;
		
		[Header("Spawn Settings")]
		[Tooltip("If true, the enemy will start patrolling immediately instead of disabled.")]
		public bool startActive = false;
		
		// ----------------------------------------------------------------
		//  Inspector — Waypoints
		// ----------------------------------------------------------------
		[Header("Waypoints")]
		public WaypointSystem waypointSystem;
		[Range(0.1f, 3f)] public float waypointReachedRadius = 0.8f;

		// ----------------------------------------------------------------
		//  Inspector — Animator
		// ----------------------------------------------------------------
		[Header("Animator Parameter Names")]
		public string animParamSpeed  = "Speed";
		public string animParamAction = "ActionState";
		public string animParamTrigger = "DeathTrigger";

		// ----------------------------------------------------------------
		//  Inspector — Audio
		// ----------------------------------------------------------------
		[Header("Audio")]
		public AudioClip[] footstepClips;
		public AudioClip[] idleClips;
		public AudioClip[] chaseClips;
		public AudioClip[] attackClips;
		public AudioClip[] stunnedClips;
		[Range(0.1f, 5f)] public float footstepInterval = 0.45f;

		// ----------------------------------------------------------------
		//  Inspector — Unity Events
		// ----------------------------------------------------------------
		[Header("Unity Events")]
		public UnityEvent                  OnEnemySpawned;
		public UnityEvent                  OnEnemyStartedChasing;
		public UnityEvent                  OnEnemyLostPlayer;
		public UnityEvent                  OnEnemyAttacked;
		public UnityEvent                  OnEnemyStunned;
		public UnityEvent                  OnEnemyRecovered;
		public UnityEvent                  OnEnemyDisabled;
		public UnityEvent<EnemyState>      OnStateChanged;
		public UnityEvent<float, float>    OnEnemyHealthChanged;   // current, max

		// ----------------------------------------------------------------
		//  Private
		// ----------------------------------------------------------------
		private NavMeshAgent       _agent;
		private Animator           _animator;
		private AudioSource        _audio;

		private EnemyState         _state = EnemyState.Disabled;
		private Transform          _player;
		private PlayerStatsManager _playerStats;

		private Vector3            _lastKnownPlayerPos;
		private bool               _playerInSight;
		private bool               _playerInSafeZone;

		private float              _attackTimer;
		private float              _footstepTimer;
		private int                _currentWaypoint;
		private bool               _waitingAtWaypoint;

		private int                _animSpeedHash;
		private int                _animActionHash;

		private Coroutine          _respawnCoroutine;
		private Coroutine          _audioCoroutine;
		private int _animDeathHash;

		// Stuck detection
		private float              _stuckCheckTimer;
		private Vector3            _lastPositionCheck;
		private int                _stuckCount;
		private const float        StuckCheckInterval  = 3f;
		private const float        StuckMoveThreshold  = 0.4f;
		private const int          StuckCountThreshold = 2;

		// Read-only
		public EnemyState CurrentState  => _state;
		public bool       PlayerVisible => _playerInSight;
		public float      HealthPercent => _currentHealth / maxHealth;
		private float _idleTimer;
		private const float IdleTimeoutBeforeReroute = 5f;

		// ----------------------------------------------------------------
		//  Lifecycle
		// ----------------------------------------------------------------
		private void Awake()
		{
			_agent    = GetComponent<NavMeshAgent>();
			_animator = GetComponent<Animator>();
			_audio    = GetComponent<AudioSource>();

			_animSpeedHash   = Animator.StringToHash(animParamSpeed);
			_animActionHash  = Animator.StringToHash(animParamAction);
			_animDeathHash   = Animator.StringToHash(animParamTrigger);
		}

		private void Start()
		{
			_player      = GameObject.FindGameObjectWithTag("Player")?.transform;
			_playerStats = PlayerStatsManager.Instance;

			if (_playerStats != null)
				_playerStats.OnPlayerDied += OnPlayerDied;

			_currentHealth = maxHealth;

			if (startActive)
			{
				gameObject.SetActive(true);
				_agent.enabled = true;
				SetState(EnemyState.Patrolling);
				OnEnemySpawned?.Invoke();
			}
			else
			{
				gameObject.SetActive(false);
			}
		}

		private void Update()
		{
			if (_state == EnemyState.Disabled) return;

			TickDetection();
			TickStateMachine();
			TickAnimator();
			TickFootsteps();

			_attackTimer -= Time.deltaTime;
		}

		private void OnDestroy()
		{
			if (_playerStats != null)
				_playerStats.OnPlayerDied -= OnPlayerDied;
		}

		// ----------------------------------------------------------------
		//  PUBLIC API
		// ----------------------------------------------------------------

		/// <summary>
		/// Spawns the enemy at worldPosition and begins chasing the player.
		/// </summary>
		public void SpawnAt(Vector3 worldPosition)
		{
			if (!NavMesh.SamplePosition(worldPosition, out NavMeshHit hit, 5f, NavMesh.AllAreas))
			{
				Debug.LogWarning("[EnemyAI] SpawnAt: No NavMesh near " + worldPosition);
				return;
			}

			if (_respawnCoroutine != null) StopCoroutine(_respawnCoroutine);

			transform.position = hit.position;
			gameObject.SetActive(true);
			_agent.enabled = true;
			_agent.Warp(hit.position);

			SetState(EnemyState.Chasing);
			OnEnemySpawned?.Invoke();
		}

		/// <summary>
		/// Called by ElectricZone. Reduces enemy HP — when it reaches 0 the enemy falls.
		/// Melee and bullets have no effect; only electricity works.
		/// </summary>
		public void ApplyElectricDamage()
		{
			if (_state == EnemyState.Disabled || _state == EnemyState.Stunned) return;

			_currentHealth -= electricDamagePerHit;
			_currentHealth  = Mathf.Max(0f, _currentHealth);

			OnEnemyHealthChanged?.Invoke(_currentHealth, maxHealth);

			Debug.Log($"[EnemyAI] Electric hit — Health: {_currentHealth}/{maxHealth}");

			if (_currentHealth <= 0f)
			{
				// Reset HP for the next respawn cycle
				_currentHealth = maxHealth;

				if (_respawnCoroutine != null) StopCoroutine(_respawnCoroutine);
				_respawnCoroutine = StartCoroutine(StunAndRespawn());
			}
		}

		/// <summary>
		/// Informs the AI that the player entered or left a safe zone.
		/// </summary>
		public void SetPlayerInSafeZone(bool inZone)
		{
			_playerInSafeZone = inZone;
		}

		/// <summary>
		/// Swaps the WaypointSystem at runtime and restarts patrol from waypoint 0.
		/// </summary>
		public void SetWaypointSystem(WaypointSystem newSystem)
		{
			waypointSystem   = newSystem;
			_currentWaypoint = 0;
			Debug.Log("[EnemyAI] WaypointSystem changed to: " + newSystem.name);
		}

		/// <summary>
		/// Forces the enemy back to waypoint patrol immediately.
		/// </summary>
		public void ForceReturnToPatrol()
		{
			SetState(EnemyState.Patrolling);
		}

		// ----------------------------------------------------------------
		//  Detection
		// ----------------------------------------------------------------
		private void TickDetection()
		{
			if (_player == null) return;

			Vector3 eyePos       = transform.position + eyeOffset;
			Vector3 dirToPlayer  = _player.position - eyePos;
			float   distToPlayer = dirToPlayer.magnitude;

			bool withinRange = distToPlayer <= sightRange;
			bool withinAngle = Vector3.Angle(transform.forward, dirToPlayer.normalized) <= sightAngle * 0.5f;
			bool lineOfSight = false;

			if (withinRange && withinAngle)
				lineOfSight = !Physics.Raycast(eyePos, dirToPlayer.normalized, distToPlayer, obstructionMask);

			bool canHear = distToPlayer <= hearingRange;

			_playerInSight = lineOfSight;

			if (_playerInSight || canHear)
			{
				if (_playerInSafeZone && distToPlayer > safeZoneIgnoreDistance)
				{
					if (_state == EnemyState.Chasing || _state == EnemyState.Investigating)
					{
						_lastKnownPlayerPos = _player.position;
						SetState(EnemyState.Investigating);
						OnEnemyLostPlayer?.Invoke();
					}
					return;
				}

				_lastKnownPlayerPos = _player.position;

				if (_state == EnemyState.Patrolling || _state == EnemyState.Investigating)
				{
					SetState(EnemyState.Chasing);
					OnEnemyStartedChasing?.Invoke();
				}
			}
			else
			{
				if (_state == EnemyState.Chasing)
				{
					SetState(EnemyState.Investigating);
					OnEnemyLostPlayer?.Invoke();
				}
			}
		}

		// ----------------------------------------------------------------
		//  State Machine
		// ----------------------------------------------------------------
		private void TickStateMachine()
		{
			switch (_state)
			{
			case EnemyState.Patrolling:    TickPatrol();      break;
			case EnemyState.Investigating: TickInvestigate(); break;
			case EnemyState.Chasing:       TickChase();       break;
			case EnemyState.Attacking:     TickAttack();      break;
			case EnemyState.Stunned:
			case EnemyState.Recovering:    /* coroutine */    break;
			}
		}

		private void TickPatrol()
		{
			if (waypointSystem == null || waypointSystem.WaypointCount == 0) return;
			if (_waitingAtWaypoint) return;

			_agent.speed = patrolSpeed;
			Transform wp = waypointSystem.GetWaypoint(_currentWaypoint);
			_agent.SetDestination(wp.position);

			if (_agent.velocity.magnitude < 0.2f)
			{
				_idleTimer += Time.deltaTime;

				if (_idleTimer >= IdleTimeoutBeforeReroute)
				{
					_idleTimer       = 0f;
					_currentWaypoint = GetNearestWaypointIndex();
					_agent.ResetPath();
					Debug.Log("[EnemyAI] Idle timeout — rerouting to nearest waypoint.");
				}
			}
			else
			{
				_idleTimer = 0f;
			}

			if (Vector3.Distance(transform.position, wp.position) <= waypointReachedRadius)
			{
				_idleTimer = 0f;

				if (waypointSystem.ShouldDisableAtWaypoint(_currentWaypoint))
				{
					StartCoroutine(DisableAtWaypoint(_currentWaypoint));
					return;
				}

				_currentWaypoint = waypointSystem.NextWaypoint(_currentWaypoint);

				float waitTime = waypointSystem.GetWaitTime(_currentWaypoint);
				if (waitTime > 0f)
					StartCoroutine(WaitAtWaypoint(waitTime));
			}
		}

		private void TickInvestigate()
		{
			if (_lastKnownPlayerPos == Vector3.zero)
			{
				SetState(EnemyState.Patrolling);
				return;
			}

			_agent.speed = investigateSpeed;
			_agent.SetDestination(_lastKnownPlayerPos);

			if (Vector3.Distance(transform.position, _lastKnownPlayerPos) <= waypointReachedRadius)
			{
				_waitingAtWaypoint  = false;
				_lastKnownPlayerPos = Vector3.zero;
				SetState(EnemyState.Patrolling);
			}
		}

		private void TickChase()
		{
			if (_player == null) return;
			_agent.speed = chaseSpeed;
			_agent.SetDestination(_player.position);

			if (Vector3.Distance(transform.position, _player.position) <= attackRange)
				SetState(EnemyState.Attacking);

			CheckStuckAndReposition();
		}

		private void TickAttack()
		{
			if (_player == null) { SetState(EnemyState.Patrolling); return; }

			_agent.ResetPath();

			float dist = Vector3.Distance(transform.position, _player.position);

			if (dist > attackRange * 1.2f)
			{
				SetState(EnemyState.Chasing);
				return;
			}

			if (!_playerInSight && dist > hearingRange)
			{
				SetState(EnemyState.Investigating);
				return;
			}

			Vector3 dir = (_player.position - transform.position).normalized;
			dir.y = 0f;
			if (dir != Vector3.zero)
				transform.rotation = Quaternion.Slerp(transform.rotation,
				Quaternion.LookRotation(dir), 10f * Time.deltaTime);

			if (_attackTimer <= 0f)
			{
				_attackTimer = attackCooldown;
				PerformAttack();
			}
		}

		private void PerformAttack()
		{
			SetAnimAction(EnemyAnimAction.Attack);
			PlayRandom(attackClips);
			_playerStats?.TakeDamage(damageAmount);
			OnEnemyAttacked?.Invoke();
		}

		// ----------------------------------------------------------------
		//  Stuck / Repositioning
		// ----------------------------------------------------------------
		private void CheckStuckAndReposition()
		{
			_stuckCheckTimer -= Time.deltaTime;
			if (_stuckCheckTimer > 0f) return;

			_stuckCheckTimer = StuckCheckInterval;

			float moved = Vector3.Distance(transform.position, _lastPositionCheck);
			_lastPositionCheck = transform.position;

			if (moved < StuckMoveThreshold)
			{
				_stuckCount++;
				if (_stuckCount >= StuckCountThreshold)
				{
					_stuckCount = 0;
					TryAmbushReposition();
				}
			}
			else
			{
				_stuckCount = 0;
			}
		}

		private void TryAmbushReposition()
		{
			if (_player == null || waypointSystem == null) return;

			if (Vector3.Distance(transform.position, _player.position) < minDisappearDistance)
			{
				_stuckCount = 0;
				return;
			}

			Transform best = waypointSystem.GetAmbushPoint(_player.position, respawnMinDistFromPlayer);
			if (best == null)
			{
				Vector3 randomDir = UnityEngine.Random.insideUnitSphere.normalized;
				randomDir.y = 0f;
				Vector3 candidate = _player.position + randomDir * respawnMinDistFromPlayer;
				if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 5f, NavMesh.AllAreas))
					_agent.Warp(hit.position);
				return;
			}

			if (NavMesh.SamplePosition(best.position, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
				_agent.Warp(navHit.position);
		}

		// ----------------------------------------------------------------
		//  Coroutines
		// ----------------------------------------------------------------
		private IEnumerator WaitAtWaypoint(float seconds)
		{
			_waitingAtWaypoint = true;
			SetAnimAction(EnemyAnimAction.Idle);
			yield return new WaitForSeconds(seconds);
			_waitingAtWaypoint = false;
		}

		private IEnumerator DisableAtWaypoint(int wpIndex)
		{
			float disableTime = waypointSystem.GetDisableDuration(wpIndex);
			_agent.ResetPath();
			SetAnimAction(EnemyAnimAction.Idle);
			yield return new WaitForSeconds(0.5f);

			gameObject.SetActive(false);
			SetState(EnemyState.Disabled);
			OnEnemyDisabled?.Invoke();

			yield return new WaitForSeconds(disableTime);

			_currentWaypoint = waypointSystem.NextWaypoint(wpIndex);
			gameObject.SetActive(true);
			SetState(EnemyState.Patrolling);
			OnEnemySpawned?.Invoke();
		}

		private IEnumerator StunAndRespawn()
		{
			SetState(EnemyState.Stunned);
			_agent.ResetPath();
			_agent.enabled = false;
			PlayRandom(stunnedClips);
			OnEnemyStunned?.Invoke();

			SetAnimAction(EnemyAnimAction.Death);
			yield return null;

			_animator.ResetTrigger(_animDeathHash);
			_animator.SetTrigger(_animDeathHash);

			yield return new WaitForSeconds(recoverDuration);

			float waitedExtra = 0f;
			const float maxExtraWait = 30f;
			while (_player != null &&
				Vector3.Distance(transform.position, _player.position) < minDisappearDistance &&
				waitedExtra < maxExtraWait)
			{
				waitedExtra += Time.deltaTime;
				yield return null;
			}

			gameObject.SetActive(false);
			SetState(EnemyState.Disabled);
			OnEnemyDisabled?.Invoke();

			_animator.Rebind();
			_animator.Update(0f);

			yield return new WaitForSeconds(respawnCooldown);

			Vector3 spawnPos = FindRespawnPosition();
			transform.position = spawnPos;
			gameObject.SetActive(true);
			_agent.enabled = true;
			_agent.Warp(spawnPos);

			SetAnimAction(EnemyAnimAction.Idle);
			SetState(EnemyState.Patrolling);
			OnEnemyRecovered?.Invoke();
			OnEnemySpawned?.Invoke();
		}

		private Vector3 FindRespawnPosition()
		{
			if (_player == null)
				return waypointSystem != null
				? waypointSystem.GetWaypoint(0).position
				: transform.position;

			if (waypointSystem != null)
			{
				Transform ambush = waypointSystem.GetAmbushPoint(_player.position, respawnMinDistFromPlayer);
				if (ambush != null) return ambush.position;
			}

			for (int i = 0; i < 10; i++)
			{
				Vector3 dir = UnityEngine.Random.insideUnitSphere.normalized;
				dir.y = 0f;
				Vector3 pos = _player.position + dir *
				(respawnMinDistFromPlayer + UnityEngine.Random.Range(0f, 5f));

				if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
					return hit.position;
			}

			return transform.position;
		}

		// ----------------------------------------------------------------
		//  State Transition
		// ----------------------------------------------------------------
		private void SetState(EnemyState next)
		{
			if (_state == next) return;

			if (_state == EnemyState.Attacking)
				SetAnimAction(EnemyAnimAction.None);

			_state = next;
			OnStateChanged?.Invoke(_state);

			StopAmbientAudio();

			switch (_state)
			{
			case EnemyState.Patrolling:
			    _currentWaypoint   = GetNearestWaypointIndex();
			    _waitingAtWaypoint = false;
			    _lastKnownPlayerPos = Vector3.zero;
			    _agent.ResetPath();
			    _audioCoroutine = StartCoroutine(LoopAudio(idleClips, 8f, 15f));
			    _agent.speed    = patrolSpeed;
			    break;
			case EnemyState.Chasing:
				_audioCoroutine = StartCoroutine(LoopAudio(chaseClips, 4f, 8f));
				_agent.speed    = chaseSpeed;
				break;
			case EnemyState.Investigating:
				_agent.ResetPath();
				_agent.speed = investigateSpeed;
				break;
			}
		}
		
		private int GetNearestWaypointIndex()
		{
			if (waypointSystem == null || waypointSystem.WaypointCount == 0)
				return 0;

			int   nearest = 0;
			float minDist = float.MaxValue;

			for (int i = 0; i < waypointSystem.WaypointCount; i++)
			{
				float dist = Vector3.Distance(transform.position,
					waypointSystem.GetWaypoint(i).position);
				if (dist < minDist)
				{
					minDist  = dist;
					nearest  = i;
				}
			}

			return nearest;
		}

		// ----------------------------------------------------------------
		//  Animator
		// ----------------------------------------------------------------
		private void TickAnimator()
		{
			float speedPct = _agent.velocity.magnitude / chaseSpeed;
			_animator.SetFloat(_animSpeedHash, speedPct, 0.1f, Time.deltaTime);
		}

		private void SetAnimAction(EnemyAnimAction action)
		{
			_animator.SetInteger(_animActionHash, (int)action);
		}

		// ----------------------------------------------------------------
		//  Audio
		// ----------------------------------------------------------------
		private void TickFootsteps()
		{
			if (_state != EnemyState.Patrolling &&
				_state != EnemyState.Chasing    &&
				_state != EnemyState.Investigating) return;

			if (_agent.velocity.magnitude < 0.2f) return;

			_footstepTimer -= Time.deltaTime;
			if (_footstepTimer <= 0f)
			{
				_footstepTimer = footstepInterval;
				PlayRandom(footstepClips, 0.6f);
			}
		}

		private void PlayRandom(AudioClip[] clips, float volume = 1f)
		{
			if (clips == null || clips.Length == 0) return;
			AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Length)];
			if (clip != null) _audio.PlayOneShot(clip, volume);
		}

		private void StopAmbientAudio()
		{
			if (_audioCoroutine != null) StopCoroutine(_audioCoroutine);
		}

		private IEnumerator LoopAudio(AudioClip[] clips, float minInterval, float maxInterval)
		{
			while (true)
			{
				yield return new WaitForSeconds(UnityEngine.Random.Range(minInterval, maxInterval));
				PlayRandom(clips);
			}
		}

		// ----------------------------------------------------------------
		//  Player Died
		// ----------------------------------------------------------------
		private void OnPlayerDied()
		{
			SetState(EnemyState.Patrolling);
			_agent.ResetPath();
		}
	}

	public enum EnemyAnimAction
	{
		None   = 0,
		Idle   = 1,
		Walk   = 2,
		Run    = 3,
		Attack = 4,
		Hit    = 5,
		Death  = 6,
		ClampL = 7,
		ClampR = 8,
		Back   = 9
	}
}