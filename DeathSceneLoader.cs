using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using AZE.HorrorInventory;

namespace AZE.HorrorEnemy
{
	/// <summary>
	/// Attach to any GameObject in the game scene (e.g. GameManager).
	/// Listens to PlayerStatsManager.OnPlayerDied, cleans up persistent objects,
	/// resets cursor/timescale/audio, then loads the death scene.
	/// </summary>
	public class DeathSceneLoader : MonoBehaviour
	{
		[Header("Death Scene")]
		[Tooltip("Exact name of the scene to load on player death (must be in Build Settings).")]
		public string deathSceneName = "DeathScreen";
		[Tooltip("Seconds of delay before loading the death scene.")]
		[Range(0f, 10f)] public float deathDelay = 2f;

		[Header("Cleanup on Death")]
		[Tooltip("Names of DontDestroyOnLoad root GameObjects to destroy before loading. " +
		"Check the Hierarchy in Play mode — the root object is called 'DontDestroyOnLoad'. " +
		"Add the names of children you want destroyed (e.g. 'SettingsManager').")]
		public string[] dontDestroyObjectNames = { "DontDestroyOnLoad" };
		[Tooltip("Resets cursor to visible and unlocked before loading the death scene.")]
		public bool resetCursor = true;
		[Tooltip("Sets Time.timeScale back to 1 in case the game was paused.")]
		public bool resetTimeScale = true;
		[Tooltip("Unpauses AudioListener in case it was muted by a pause menu.")]
		public bool resetAudio = true;

		[Header("Unity Events")]
		public UnityEvent OnDeathTriggered;

		private bool _triggered;

		private void Start()
		{
			PlayerStatsManager stats = PlayerStatsManager.Instance;
			if (stats != null)
				stats.OnPlayerDied += HandlePlayerDied;
			else
				Debug.LogWarning("[DeathSceneLoader] PlayerStatsManager.Instance not found.");
		}

		private void OnDestroy()
		{
			if (PlayerStatsManager.Instance != null)
				PlayerStatsManager.Instance.OnPlayerDied -= HandlePlayerDied;
		}

		private void HandlePlayerDied()
		{
			if (_triggered) return;
			_triggered = true;

			OnDeathTriggered?.Invoke();
			StartCoroutine(LoadDeathScene());
		}

		private IEnumerator LoadDeathScene()
		{
			yield return new WaitForSeconds(deathDelay);
			CleanupBeforeLoad();
			SceneManager.LoadScene(deathSceneName);
		}

		private void CleanupBeforeLoad()
		{
			if (resetCursor)
			{
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible   = true;
			}

			if (resetTimeScale)
				Time.timeScale = 1f;

			if (resetAudio)
				AudioListener.pause = false;

			DestroyDontDestroyObjects();
		}

		private void DestroyDontDestroyObjects()
		{
			if (dontDestroyObjectNames == null || dontDestroyObjectNames.Length == 0) return;

			GameObject[] roots = GetDontDestroyOnLoadRoots();

			foreach (GameObject root in roots)
			{
				TryDestroy(root);

				foreach (Transform child in root.transform)
					TryDestroy(child.gameObject);
			}
		}

		private void TryDestroy(GameObject go)
		{
			foreach (string targetName in dontDestroyObjectNames)
			{
				if (string.IsNullOrEmpty(targetName)) continue;
				if (go.name == targetName)
				{
					Debug.Log("[DeathSceneLoader] Destroying: " + go.name);
					Destroy(go);
					return;
				}
			}
		}

		private static GameObject[] GetDontDestroyOnLoadRoots()
		{
			GameObject probe = new GameObject("__DDOL_Probe__");
			DontDestroyOnLoad(probe);
			UnityEngine.SceneManagement.Scene ddolScene = probe.scene;
			Destroy(probe);
			return ddolScene.GetRootGameObjects();
		}
	}
}