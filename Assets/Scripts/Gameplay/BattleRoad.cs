using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class BattleRoad : MonoBehaviour
    {
        private Mesh _mesh;
        private Material _material;

        internal static void Create(BattleArt art, PathManager path, float width, string surface)
        {
            var road = new GameObject("Continuous cobblestone road");
            road.transform.SetParent(art.transform, false);
            road.AddComponent<BattleRoad>().Build(path, width, art.Texture(surface));
        }

        private void Build(PathManager path, float width, Texture2D texture)
        {
            float length = path.TotalPathLength;
            const float entranceExtension = 1.6f;
            const float exitExtension = .35f;
            const float stoneRepeatSize = 1.65f;
            float visualLength = length + entranceExtension + exitExtension;
            int slices = Mathf.Max(2, Mathf.CeilToInt(visualLength / .14f));
            var centers = new Vector3[slices + 1];
            var normals = new Vector3[centers.Length];
            var halfWidths = new Vector2[centers.Length];
            var vertices = new Vector3[centers.Length * 3];
            var uv = new Vector2[vertices.Length];
            var edgeUv = new Vector2[vertices.Length];
            var indices = new int[slices * 12];
            for (int i = 0; i <= slices; i++)
            {
                float distance = visualLength * i / slices - entranceExtension;
                float pathDistance = Mathf.Clamp(distance, 0f, length);
                Vector3 direction = (path.GetPointAtDistance(pathDistance + .18f) -
                    path.GetPointAtDistance(pathDistance - .18f)).normalized;
                centers[i] = path.GetPointAtDistance(pathDistance) + direction * (distance - pathDistance);
                normals[i] = new Vector3(-direction.y, direction.x, 0f);
                float halfWidth = width * (.5f + .017f * Mathf.Sin(distance * 2.2f));
                halfWidths[i] = Vector2.one * halfWidth;
            }

            // At sharp bends, keep the inside edge from folding over the previous slice.
            for (int i = 0; i < slices; i++)
            {
                Vector3 step = centers[i + 1] - centers[i];
                float spacing = step.magnitude;
                Vector3 tangent = step.normalized;
                float limit = spacing * .44f;
                halfWidths[i] = ClampRoadJoin(halfWidths[i], Vector3.Dot(normals[i], tangent), limit);
                halfWidths[i + 1] = ClampRoadJoin(halfWidths[i + 1], -Vector3.Dot(normals[i + 1], tangent), limit);
            }

            Vector2 maxWidthChange = Vector2.one * .08f;
            for (int i = 1; i <= slices; i++)
                halfWidths[i] = Vector2.Min(halfWidths[i], halfWidths[i - 1] + maxWidthChange);
            for (int i = slices - 1; i >= 0; i--)
                halfWidths[i] = Vector2.Min(halfWidths[i], halfWidths[i + 1] + maxWidthChange);

            for (int i = 0; i <= slices; i++)
            {
                float distance = visualLength * i / slices - entranceExtension;
                float endFade = Mathf.Min(distance + entranceExtension, length + exitExtension - distance) / .45f;
                int left = i * 3;
                vertices[left] = centers[i] + normals[i] * halfWidths[i].x;
                vertices[left + 1] = centers[i];
                vertices[left + 2] = centers[i] - normals[i] * halfWidths[i].y;
                for (int j = 0; j < 3; j++)
                {
                    uv[left + j] = (Vector2)vertices[left + j] / stoneRepeatSize;
                    edgeUv[left + j] = new Vector2(1f - j * .5f, Mathf.Clamp01(endFade));
                }
                if (i == slices) continue;
                for (int side = 0; side < 2; side++)
                {
                    int a = left + side;
                    int t = i * 12 + side * 6;
                    indices[t] = a;
                    indices[t + 1] = a + 3;
                    indices[t + 2] = a + 1;
                    indices[t + 3] = a + 1;
                    indices[t + 4] = a + 3;
                    indices[t + 5] = a + 4;
                }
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
                mainTexture = texture
            };
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = -15;
        }

        private static Vector2 ClampRoadJoin(Vector2 widths, float projection, float limit)
        {
            return new Vector2(
                Mathf.Min(widths.x, limit / Mathf.Max(.00001f, projection)),
                Mathf.Min(widths.y, limit / Mathf.Max(.00001f, -projection)));
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }
    }
}
