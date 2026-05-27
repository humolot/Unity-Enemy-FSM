using UnityEngine;
using AZE.HorrorEnemy;

public class EnemySpawnPoint : MonoBehaviour
{
	[Tooltip("Drag the Enemy here.")]
	public EnemyAI enemy;

	[Tooltip("If empty, uses this GameObject position.")]
	public Transform customSpawnPoint;

	[Tooltip("WaypointSystem the enemy will use when spawned here. If empty, keeps the current one.")]
	public WaypointSystem waypointSystem;

	public void SpawnEnemy()
	{
		Transform point = customSpawnPoint != null ? customSpawnPoint : transform;

		// Change the WaypointSystem before spawning
		if (waypointSystem != null)
			enemy.SetWaypointSystem(waypointSystem);

		enemy.SpawnAt(point.position);
	}
}