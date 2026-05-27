#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace AZE.HorrorEnemy.Editor
{
    [CustomEditor(typeof(WaypointSystem))]
    public class WaypointSystemEditor : UnityEditor.Editor
    {
        private WaypointSystem _ws;

        private void OnEnable() => _ws = (WaypointSystem)target;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Waypoint Tools", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("+ Add Waypoint"))
            {
                Undo.RecordObject(_ws, "Add Waypoint");

                int idx      = _ws.waypoints.Count;
                GameObject go = new GameObject("Waypoint_" + idx);
                Undo.RegisterCreatedObjectUndo(go, "Add Waypoint");
                go.transform.SetParent(_ws.transform, false);

                // Offset from last
                if (idx > 0 && _ws.waypoints[idx - 1].point != null)
                    go.transform.position = _ws.waypoints[idx - 1].point.position + Vector3.forward * 2f;

                _ws.waypoints.Add(new WaypointData { point = go.transform, label = "WP " + idx });
                EditorUtility.SetDirty(_ws);
            }

            GUI.enabled = _ws.waypoints.Count > 0;
            if (GUILayout.Button("- Remove Last"))
            {
                Undo.RecordObject(_ws, "Remove Waypoint");
                int last = _ws.waypoints.Count - 1;
                if (_ws.waypoints[last].point != null)
                    Undo.DestroyObjectImmediate(_ws.waypoints[last].point.gameObject);
                _ws.waypoints.RemoveAt(last);
                EditorUtility.SetDirty(_ws);
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Select All Waypoints in Scene"))
            {
                var transforms = new System.Collections.Generic.List<Object>();
                foreach (var wp in _ws.waypoints)
                    if (wp.point != null) transforms.Add(wp.point.gameObject);
                Selection.objects = transforms.ToArray();
            }

            serializedObject.ApplyModifiedProperties();
        }

        // Scene GUI — drag handles on waypoints
        private void OnSceneGUI()
        {
            if (_ws.waypoints == null) return;

            foreach (var wp in _ws.waypoints)
            {
                if (wp.point == null) continue;

                EditorGUI.BeginChangeCheck();
                Vector3 newPos = Handles.PositionHandle(wp.point.position, wp.point.rotation);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(wp.point, "Move Waypoint");
                    wp.point.position = newPos;
                }
            }
        }
    }
}
#endif
