using UnityEngine;

namespace StealthGame
{
    public class DronePatrolPath : MonoBehaviour
    {
        public Transform[] waypoints;

        public int Count => waypoints != null ? waypoints.Length : 0;

        public Vector3 GetWaypoint(int index)
        {
            if (waypoints == null || waypoints.Length == 0) return transform.position;
            int i = ((index % waypoints.Length) + waypoints.Length) % waypoints.Length;
            return waypoints[i] != null ? waypoints[i].position : transform.position;
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length == 0) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawWireSphere(waypoints[i].position, 0.4f);
                Transform next = waypoints[(i + 1) % waypoints.Length];
                if (next != null) Gizmos.DrawLine(waypoints[i].position, next.position);
            }
        }
    }
}
