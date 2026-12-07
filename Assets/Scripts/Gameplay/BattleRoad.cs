using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class BattleRoad : MonoBehaviour
    {
        private Mesh _mesh;
        private Material _material;

        internal static void Create(BattleArt art, PathManager path, float width, Color tint)
        {
            var road = new GameObject("Continuous cobblestone road");
            road.transform.SetParent(art.transform, false);
            road.AddComponent<BattleRoad>().Build(path, width, art.Texture("CobbleSurface"), tint);
        }

        private void Build(PathManager path, float width, Texture2D texture, Color tint)
        {
            float length = path.TotalPathLength;
            const float entranceExtension = 1.6f;
            const float exitExtension = .35f;
            const float stoneRepeatSize = 1.65f;
            float visualLength = length + entranceExtension + exitExtension;
            int slices = Mathf.Max(2, Mathf.CeilToInt(visualLength / .14f));
            var vertices = new Vector3[(slices + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var edgeUv = new Vector2[vertices.Length];
            var indices = new int[slices * 6];
            for (int i = 0; i <= slices; i++)
            {
                float distance = visualLength * i / slices - entranceExtension;
                float pathDistance = Mathf.Clamp(distance, 0f, length);
                Vector3 direction = (path.GetPointAtDistance(pathDistance + .18f) -
                    path.GetPointAtDistance(pathDistance - .18f)).normalized;
                Vector3 center = path.GetPointAtDistance(pathDistance) + direction * (distance - pathDistance);
                Vector3 normal = new(-direction.y, direction.x, 0f);
                float halfWidth = width * (.5f + .017f * Mathf.Sin(distance * 2.2f));
                int left = i * 2;
                vertices[left] = center + normal * halfWidth;
                vertices[left + 1] = center - normal * halfWidth;
                uv[left] = (Vector2)vertices[left] / stoneRepeatSize;
                uv[left + 1] = (Vector2)vertices[left + 1] / stoneRepeatSize;
                float endFade = Mathf.Min(distance + entranceExtension, length + exitExtension - distance) / .45f;
                edgeUv[left] = new Vector2(1f, Mathf.Clamp01(endFade));
                edgeUv[left + 1] = new Vector2(0f, Mathf.Clamp01(endFade));
                if (i == slices) continue;
                int t = i * 6;
                indices[t] = left;
                indices[t + 1] = left + 2;
                indices[t + 2] = left + 1;
                indices[t + 3] = left + 1;
                indices[t + 4] = left + 2;
                indices[t + 5] = left + 3;
            }

            _mesh = new Mesh { name = "Continuous spline road" };
            _mesh.vertices = vertices;
            _mesh.uv = uv;
            _mesh.uv2 = edgeUv;
            _mesh.triangles = indices;
            _mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            _material = new Material(Resources.Load<Shader>("Shaders/Cobblestone"))
            {
                mainTexture = texture,
                color = tint
            };
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = -15;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
