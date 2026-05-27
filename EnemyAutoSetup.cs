#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;

namespace AZE.HorrorEnemy.Editor
{
    /// <summary>
    /// Menu: AZE / Horror Enemy / Setup Enemy in Scene
    /// Creates and configures all required components on the selected GameObject,
    /// or creates a new one if nothing is selected.
    /// </summary>
    public static class EnemyAutoSetup
    {
        [MenuItem("AZE/Horror Enemy/Setup Enemy in Scene")]
        public static void SetupEnemy()
        {
            GameObject target = Selection.activeGameObject;

            if (target == null)
            {
                target = new GameObject("HorrorEnemy");
                Undo.RegisterCreatedObjectUndo(target, "Create HorrorEnemy");
            }

            Undo.RecordObject(target, "Auto-Setup HorrorEnemy");

            // --- NavMeshAgent ---
            if (target.GetComponent<NavMeshAgent>() == null)
            {
                NavMeshAgent agent         = target.AddComponent<NavMeshAgent>();
                agent.speed                = 1.4f;
                agent.angularSpeed         = 200f;
                agent.acceleration         = 8f;
                agent.stoppingDistance     = 0.5f;
                agent.radius               = 0.35f;
                agent.height               = 1.8f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            }

            // --- Animator ---
            if (target.GetComponent<Animator>() == null)
                target.AddComponent<Animator>();

            // --- AudioSource ---
            if (target.GetComponent<AudioSource>() == null)
            {
                AudioSource audio      = target.AddComponent<AudioSource>();
                audio.spatialBlend     = 1f;   // full 3D
                audio.minDistance      = 1f;
                audio.maxDistance      = 20f;
                audio.rolloffMode      = AudioRolloffMode.Linear;
                audio.playOnAwake      = false;
            }

            // --- Capsule Collider (for physics / trigger detection) ---
            if (target.GetComponent<CapsuleCollider>() == null)
            {
                CapsuleCollider cap = target.AddComponent<CapsuleCollider>();
                cap.radius          = 0.35f;
                cap.height          = 1.8f;
                cap.center          = new Vector3(0f, 0.9f, 0f);
            }

            // --- Rigidbody (kinematic — NavMesh handles movement) ---
            if (target.GetComponent<Rigidbody>() == null)
            {
                Rigidbody rb         = target.AddComponent<Rigidbody>();
                rb.isKinematic       = true;
                rb.useGravity        = false;
                rb.constraints       = RigidbodyConstraints.FreezeAll;
            }

            // --- EnemyAI ---
            EnemyAI ai = target.GetComponent<EnemyAI>();
            if (ai == null)
                ai = target.AddComponent<EnemyAI>();

            // Layer masks — defaults
            ai.playerMask      = LayerMask.GetMask("Default");
            ai.obstructionMask = LayerMask.GetMask("Default");

            // --- WaypointSystem child ---
            Transform wpChild = target.transform.Find("WaypointSystem");
            if (wpChild == null)
            {
                GameObject wpGo = new GameObject("WaypointSystem");
                Undo.RegisterCreatedObjectUndo(wpGo, "Create WaypointSystem");
                wpGo.transform.SetParent(target.transform, false);
                wpChild = wpGo.transform;
            }

            WaypointSystem ws = wpChild.GetComponent<WaypointSystem>();
            if (ws == null)
                ws = wpChild.gameObject.AddComponent<WaypointSystem>();

            ai.waypointSystem = ws;

            // Create two starter waypoints
            if (ws.waypoints.Count == 0)
            {
                for (int i = 0; i < 2; i++)
                {
                    GameObject wGo = new GameObject("Waypoint_" + i);
                    Undo.RegisterCreatedObjectUndo(wGo, "Create Waypoint");
                    wGo.transform.SetParent(wpChild, false);
                    wGo.transform.localPosition = new Vector3(i * 3f, 0f, 0f);

                    ws.waypoints.Add(new WaypointData
                    {
                        point = wGo.transform,
                        label = "WP " + i
                    });
                }
            }

            Selection.activeGameObject = target;
            EditorUtility.SetDirty(target);

            Debug.Log("[EnemyAutoSetup] Enemy configured successfully on: " + target.name);
            EditorUtility.DisplayDialog(
                "Horror Enemy Setup",
                "Enemy configured on: " + target.name + "\n\n" +
                "Steps remaining:\n" +
                "1. Assign your Animator Controller with a 'Speed' (float) and 'ActionState' (int) parameter.\n" +
                "2. Set Player layer mask in EnemyAI inspector.\n" +
                "3. Set Obstruction layer mask (walls, floors).\n" +
                "4. Add Audio clips to EnemyAI inspector.\n" +
                "5. Move Waypoint transforms to patrol positions.\n" +
                "6. Add DeathSceneLoader to your scene and set your death scene name.",
                "OK"
            );
        }

        [MenuItem("AZE/Horror Enemy/Create Safe Zone")]
        public static void CreateSafeZone()
        {
            GameObject go = new GameObject("SafeZone");
            Undo.RegisterCreatedObjectUndo(go, "Create SafeZone");

            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger   = true;
            bc.size        = new Vector3(4f, 3f, 4f);
            bc.center      = new Vector3(0f, 1.5f, 0f);

            go.AddComponent<SafeZone>();

            Selection.activeGameObject = go;
            Debug.Log("[EnemyAutoSetup] SafeZone created. Position it in the scene.");
        }

        [MenuItem("AZE/Horror Enemy/Create Electric Zone")]
        public static void CreateElectricZone()
        {
            GameObject go = new GameObject("ElectricZone");
            Undo.RegisterCreatedObjectUndo(go, "Create ElectricZone");

            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger   = true;
            bc.size        = new Vector3(3f, 2f, 3f);
            bc.center      = new Vector3(0f, 1f, 0f);

            AudioSource audio    = go.AddComponent<AudioSource>();
            audio.spatialBlend   = 1f;
            audio.playOnAwake    = false;

            go.AddComponent<ElectricZone>();

            Selection.activeGameObject = go;
            Debug.Log("[EnemyAutoSetup] ElectricZone created. Position it and assign your SFX.");
        }
    }
}
#endif
