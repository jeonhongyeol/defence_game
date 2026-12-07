using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public class PathManager : MonoBehaviour
    {
        public static PathManager Instance { get; private set; }

        [Tooltip("맵의 이동 경로를 구성하는 웨이포인트 Transform 목록")]
        [SerializeField] private List<Transform> waypoints = new();
        [SerializeField] private int samplesPerSegment = 25;

        private readonly List<Vector3> _lutPoints = new();
        private readonly List<float> _cumulativeDistances = new();
        public float TotalPathLength { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            BuildLookupTable();
        }

        internal void SetWaypoints(IEnumerable<Transform> points)
        {
            waypoints.Clear();
            waypoints.AddRange(points);
            BuildLookupTable();
        }

        public void BuildLookupTable()
        {
            _lutPoints.Clear();
            _cumulativeDistances.Clear();
            TotalPathLength = 0f;

            if (waypoints.Count < 2) return;

            Vector3 prev = waypoints[0].position;
            _lutPoints.Add(prev);
            _cumulativeDistances.Add(0f);

            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                Vector3 p0 = waypoints[Mathf.Max(0, i - 1)].position;
                Vector3 p1 = waypoints[i].position;
                Vector3 p2 = waypoints[i + 1].position;
                Vector3 p3 = waypoints[Mathf.Min(waypoints.Count - 1, i + 2)].position;

                for (int s = 1; s <= samplesPerSegment; s++)
                {
                    float t = s / (float)samplesPerSegment;
                    Vector3 pt = EvaluateCatmullRom(p0, p1, p2, p3, t);
                    TotalPathLength += Vector3.Distance(prev, pt);
                    _lutPoints.Add(pt);
                    _cumulativeDistances.Add(TotalPathLength);
                    prev = pt;
                }
            }
        }

        internal bool OverlapsPath(Vector2 position, float clearance)
        {
            float limit = clearance * clearance;
            for (int i = 1; i < _lutPoints.Count; i++)
            {
                Vector2 a = _lutPoints[i - 1];
                Vector2 step = (Vector2)_lutPoints[i] - a;
                float length = step.sqrMagnitude;
                float t = length > 0f ? Mathf.Clamp01(Vector2.Dot(position - a, step) / length) : 0f;
                if ((position - (a + step * t)).sqrMagnitude < limit) return true;
            }
            return false;
        }

        public bool IsReachedEnd(float distance) => distance >= TotalPathLength;

        public Vector3 GetPointAtDistance(float distance)
        {
            if (_lutPoints.Count == 0) return Vector3.zero;
            if (distance <= 0f) return _lutPoints[0];
            if (distance >= TotalPathLength) return _lutPoints[^1];

            int idx = _cumulativeDistances.BinarySearch(distance);
            if (idx >= 0) return _lutPoints[idx];

            int nextIdx = ~idx;
            int prevIdx = Mathf.Max(0, nextIdx - 1);
            float segLen = _cumulativeDistances[nextIdx] - _cumulativeDistances[prevIdx];
            float alpha = segLen > 0.0001f ? (distance - _cumulativeDistances[prevIdx]) / segLen : 0f;
            return Vector3.Lerp(_lutPoints[prevIdx], _lutPoints[nextIdx], alpha);
        }

        internal static Vector3 EvaluateCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }
    }
}
