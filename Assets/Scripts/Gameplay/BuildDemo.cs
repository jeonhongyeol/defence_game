using AstralGuardians.Core;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed class BuildDemo : MonoBehaviour
    {
        private Camera _camera;
        private GameManager _game;
        private WaveSpawner _spawner;
        private Sprite _sprite;

        private void Awake()
        {
            _sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f), 1f);

            _camera = new GameObject("Battle Camera").AddComponent<Camera>();
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.08f, 0.10f, 0.16f);
            Update();

            _game = gameObject.AddComponent<GameManager>();
            var pool = gameObject.AddComponent<PoolManager>();
            var path = new GameObject("Enemy Path").AddComponent<PathManager>();
            var start = new GameObject("Start").transform;
            start.SetParent(path.transform);
            start.position = new Vector3(-5f, 0f, 0f);
            var end = new GameObject("Core").transform;
            end.SetParent(path.transform);
            end.position = new Vector3(5f, 0f, 0f);
            path.SetWaypoints(start, end);
            MakeMarker("Lane", Vector3.zero, new Vector2(10f, 0.45f), new Color(0.24f, 0.30f, 0.39f), -1);
            MakeMarker("Core", end.position, new Vector2(0.45f, 0.9f), Color.cyan, 0);

            var enemy = MakeMarker("Bloom Template", Vector3.zero, Vector2.one * 0.32f, Color.red, 1);
            enemy.SetActive(false);
            enemy.AddComponent<BloomEntity>();
            pool.CreatePool("Bloom", enemy, 32);
            var projectile = MakeMarker("Projectile Template", Vector3.zero, Vector2.one * 0.12f, Color.yellow, 2);
            projectile.SetActive(false);
            projectile.AddComponent<ProjectileEntity>();
            pool.CreatePool("Projectile", projectile, 32);

            _spawner = gameObject.AddComponent<WaveSpawner>();
            MakeTower(new Vector3(-2.5f, 1.15f, 0f));
            MakeTower(new Vector3(2.5f, -1.15f, 0f));
        }

        private void Update()
        {
            _camera.orthographicSize = Mathf.Max(3.5f, 6f / _camera.aspect);
        }

        private void OnGUI()
        {
            Rect safe = Screen.safeArea;
            float scale = Mathf.Max(1f, Screen.width / 560f);
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, Screen.height - safe.yMax, 0f),
                Quaternion.identity, new Vector3(scale, scale, 1f));
            GUI.Label(new Rect(12f, 8f, 300f, 26f),
                $"Wave {_game.CurrentWave}   Core {_game.CurrentLives}   Gold {_game.CurrentGold}");
            if (_game.CurrentLives > 0 && GUI.Button(new Rect(12f, 40f, 140f, 44f), "Start wave"))
                _spawner.StartNextWave();
        }

        private void MakeTower(Vector3 position)
        {
            var tower = MakeMarker("Archer", position, Vector2.one * 0.55f, Color.cyan, 0)
                .AddComponent<TowerController>();
            tower.canDetectCamo = true;
        }

        private GameObject MakeMarker(string label, Vector3 position, Vector2 size, Color color, int order)
        {
            var marker = new GameObject(label);
            marker.transform.position = position;
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.color = color;
            renderer.sortingOrder = order;
            return marker;
        }
    }
}
