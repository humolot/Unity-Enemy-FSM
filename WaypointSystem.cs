using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AZE.HorrorEnemy
{
    // -------------------------------------------------------------------
    //  Individual Waypoint Data
    // -------------------------------------------------------------------
    [System.Serializable]
    public class WaypointData
    {
        public Transform  point;
        [Tooltip("Seconds to wait at this waypoint before moving on. 0 = no wait.")]
        [Range(0f, 30f)] public float waitTime = 0f;
        [Tooltip("Gizmo label shown in the Scene view.")]
        public string label = "";
        [Tooltip("If true, the enemy disappears here and re-enables after DisableDuration.")]
        public bool disableHere = false;
        [Tooltip("Seconds the enemy stays disabled when disableHere is true.")]
        [Range(10f, 600f)] public float disableDuration = 120f;
        [Tooltip("Mark this as an ambush point — used when repositioning after being stuck.")]
        public bool isAmbushPoint = false;
    }

    // -------------------------------------------------------------------
    //  Waypoint System
    // -------------------------------------------------------------------
    public class WaypointSystem : MonoBehaviour
    {
        [Header("Patrol Waypoints")]
        public List<WaypointData> waypoints = new List<WaypointData>();

        [Header("Patrol Loop")]
        [Tooltip("PingPong reverses direction at the end; Loop jumps back to start.")]
        public PatrolMode patrolMode = PatrolMode.Loop;

        [Header("Gizmos")]
        public Color gizmoColor        = new Color(0.2f, 0.8f, 0.2f, 1f);
        public Color ambushGizmoColor  = new Color(1f, 0.4f, 0f, 1f);
        public Color disableGizmoColor = new Color(0.4f, 0.4f, 1f, 1f);
        public float gizmoSphereRadius = 0.3f;
        [Tooltip("Show numeric index labels in Scene view.")]
        public bool showLabels = true;
        [Tooltip("Show path lines between waypoints.")]
        public bool showPath   = true;

        // Ping-pong direction
        private int _pingPongDir = 1;

        // ----------------------------------------------------------------
        //  Properties
        // ----------------------------------------------------------------
        public int WaypointCount => waypoints.Count;

        // ----------------------------------------------------------------
        //  Navigation helpers
        // ----------------------------------------------------------------
        public Transform GetWaypoint(int index)
        {
            if (waypoints.Count == 0) return transform;
            index = Mathf.Clamp(index, 0, waypoints.Count - 1);
            return waypoints[index].point != null ? waypoints[index].point : transform;
        }

        public int NextWaypoint(int current)
        {
            if (waypoints.Count == 0) return 0;

            switch (patrolMode)
            {
                case PatrolMode.Loop:
                    return (current + 1) % waypoints.Count;

                case PatrolMode.PingPong:
                    int next = current + _pingPongDir;
                    if (next >= waypoints.Count) { _pingPongDir = -1; next = current - 1; }
                    if (next < 0)               { _pingPongDir =  1; next = 1; }
                    return Mathf.Clamp(next, 0, waypoints.Count - 1);

                default:
                    return 0;
            }
        }

        public float GetWaitTime(int index)
        {
            if (index < 0 || index >= waypoints.Count) return 0f;
            return waypoints[index].waitTime;
        }

        public bool ShouldDisableAtWaypoint(int index)
        {
            if (index < 0 || index >= waypoints.Count) return false;
            return waypoints[index].disableHere;
        }

        public float GetDisableDuration(int index)
        {
            if (index < 0 || index >= waypoints.Count) return 120f;
            return waypoints[index].disableDuration;
        }

        /// <summary>
        /// Returns the best ambush Transform that is at least minDist away from playerPos.
        /// Prefers ambush-tagged points. Returns null if none qualify.
        /// </summary>
        public Transform GetAmbushPoint(Vector3 playerPos, float minDist)
        {
            Transform best     = null;
            float     bestDist = 0f;

            // Pass 1 — prefer tagged ambush points
            foreach (var wp in waypoints)
            {
                if (!wp.isAmbushPoint || wp.point == null) continue;
                float d = Vector3.Distance(wp.point.position, playerPos);
                if (d >= minDist && d > bestDist)
                {
                    bestDist = d;
                    best     = wp.point;
                }
            }
            if (best != null) return best;

            // Pass 2 — any waypoint far enough
            foreach (var wp in waypoints)
            {
                if (wp.point == null) continue;
                float d = Vector3.Distance(wp.point.position, playerPos);
                if (d >= minDist && d > bestDist)
                {
                    bestDist = d;
                    best     = wp.point;
                }
            }

            return best;
        }

        // ----------------------------------------------------------------
        //  Editor: Add/Remove waypoints via context menu
        // ----------------------------------------------------------------
        [ContextMenu("Add Waypoint At Origin")]
        private void AddWaypointAtOrigin()
        {
            GameObject go = new GameObject("Waypoint_" + waypoints.Count);
            go.transform.SetParent(transform);
            go.transform.localPosition = Vector3.zero;

            waypoints.Add(new WaypointData
            {
                point = go.transform,
                label = "WP " + waypoints.Count
            });

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }

        // ----------------------------------------------------------------
        //  Gizmos
        // ----------------------------------------------------------------
        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Count == 0) return;

            for (int i = 0; i < waypoints.Count; i++)
            {
                var wp = waypoints[i];
                if (wp.point == null) continue;

                // Choose colour
                Color col = gizmoColor;
                if (wp.disableHere)    col = disableGizmoColor;
                if (wp.isAmbushPoint)  col = ambushGizmoColor;

                Gizmos.color = col;
                Gizmos.DrawSphere(wp.point.position, gizmoSphereRadius);

                // Arrow facing direction
                Gizmos.color = Color.white;
                Gizmos.DrawRay(wp.point.position + Vector3.up * gizmoSphereRadius,
                               wp.point.forward * 0.6f);

                // Path line to next
                if (showPath && i + 1 < waypoints.Count && waypoints[i + 1].point != null)
                {
                    Gizmos.color = col;
                    Gizmos.DrawLine(wp.point.position + Vector3.up * 0.05f,
                                    waypoints[i + 1].point.position + Vector3.up * 0.05f);
                }
                else if (showPath && patrolMode == PatrolMode.Loop &&
                         waypoints.Count > 1 && waypoints[0].point != null)
                {
                    Gizmos.color = new Color(col.r, col.g, col.b, 0.3f);
                    Gizmos.DrawLine(wp.point.position + Vector3.up * 0.05f,
                                    waypoints[0].point.position + Vector3.up * 0.05f);
                }

#if UNITY_EDITOR
                if (showLabels)
                {
                    string lbl = string.IsNullOrEmpty(wp.label) ? ("WP " + i) : wp.label;
                    if (wp.disableHere) lbl += " [DISABLE " + wp.disableDuration + "s]";
                    if (wp.isAmbushPoint) lbl += " [AMBUSH]";
                    if (wp.waitTime > 0f) lbl += " [WAIT " + wp.waitTime + "s]";
                    Handles.Label(wp.point.position + Vector3.up * (gizmoSphereRadius + 0.25f), lbl);
                }
#endif
            }
        }
    }

    public enum PatrolMode { Loop, PingPong }
}
