using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class BattleRoad : MonoBehaviour
    {
        private Mesh _mesh;
        private Material _material;

        internal static void Create(BattleArt art, PathManager path, float width)
        {
            var road = new GameObject("Continuous cobblestone road");
            road.transform.SetParent(art.transform, false);
            road.AddComponent<BattleRoad>().Build(path, width, art.Texture("CobbleSurface"));
        }

        private void Build(PathManager path, float width, Texture2D texture)
        {
            float length = path.TotalPathLength;
            int slices = Mathf.Max(2, Mathf.CeilToInt(length / .14f));
            var vertices = new Vector3[(slices + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var colors = new Color32[vertices.Length];
            var indices = new int[slices * 6];
            for (int i = 0; i <= slices; i++)
            {
                float distance = length * i / slices;
                Vector3 center = path.GetPointAtDistance(distance);
                Vector3 direction = (path.GetPointAtDistance(distance + .18f) -
                    path.GetPointAtDistance(distance - .18f)).normalized;
                Vector3 normal = new(-direction.y, direction.x, 0f);
                float halfWidth = width * (.5f + .017f * Mathf.Sin(distance * 2.2f));
                int left = i * 2;
                vertices[left] = center + normal * halfWidth;
                vertices[left + 1] = center - normal * halfWidth;
                uv[left] = new Vector2(distance / 2.55f, 1f);
                uv[left + 1] = new Vector2(distance / 2.55f, 0f);
                colors[left] = colors[left + 1] = new Color32(255, 255, 255, 255);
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
            _mesh.colors32 = colors;
            _mesh.triangles = indices;
            _mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            _material = new Material(Resources.Load<Shader>("Shaders/Cobblestone")) { mainTexture = texture };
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
