using UnityEngine;
using AZE.HorrorEnemy;

public class EnemySpawnTrigger : MonoBehaviour
{
	public EnemyAI enemy;
	private bool _triggered;

	private void OnTriggerEnter(Collider other)
	{
		if (_triggered) return;
		if (!other.CompareTag("Player")) return;

		_triggered = true;
		enemy.SpawnAt(enemy.transform.position);
	}
}