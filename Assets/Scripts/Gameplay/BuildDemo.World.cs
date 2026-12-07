using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private enum WorldPanel { None, Stage, Missions, Towers, Shop, Summon, Bestiary, Daily }
        private WorldPanel _worldPanel;
        private readonly Dictionary<int, Texture2D> _routePreviews = new();
        private static readonly Vector2[] DesertMedals =
        {
            new(.13f, .80f), new(.24f, .73f), new(.32f, .63f), new(.275f, .50f), new(.325f, .40f),
            new(.445f, .405f), new(.565f, .44f), new(.685f, .414f), new(.757f, .322f), new(.846f, .244f)
        };

        private void DrawStageSelect(BattleLayout hud)
        {
            bool showPanel = _worldPanel != WorldPanel.None;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !showPanel;
            float center = hud.Width * .5f;
            var title = new Rect(center - 164f, 9f, 328f, 51f);
            WorldFrame(title);
            Brand(title);
            var region = new Rect(center - 164f, 66f, 328f, 30f);
            Panel(region, Ink, Gold);
            Label(region, $"{_chapter + 1}/{Campaign.Chapters.Length}   {Campaign.Chapters[_chapter]}", _center, Cream);

            if (WorldButton(new Rect(12f, 14f, 91f, 39f), "타이틀"))
                ReturnToTitle();
            if (WorldButton(new Rect(17f, hud.Height * .47f, 70f, 45f), "이전", enabled: _chapter > 0))
                OpenRegion(_chapter - 1);
            if (WorldButton(new Rect(hud.Width - 87f, hud.Height * .47f, 70f, 45f), "다음",
                enabled: _chapter + 1 < Campaign.Chapters.Length))
                OpenRegion(_chapter + 1);

            int unlocked = Campaign.LastUnlocked;
            int start = _chapter * Campaign.StagesPerChapter;
            Vector2[] nodes = new Vector2[Campaign.StagesPerChapter];
            for (int i = 0; i < nodes.Length; i++)
            {
                float fraction = i / (float)(nodes.Length - 1);
                nodes[i] = _chapter == 2 ? ProjectMapPoint(DesertMedals[i], hud) :
                    new Vector2(Mathf.Lerp(111f, hud.Width - 113f, fraction),
                    hud.Height * (.70f - .36f * fraction) + Mathf.Sin(fraction * 7.7f + _chapter * .27f) * 36f);
                if (i > 0) DrawMapLink(nodes[i - 1], nodes[i], start + i <= unlocked);
            }
            DrawWallet(hud.Width - 206f, 16f);
            var daily = new Rect(12f, 61f, 104f, 55f);
            if (WorldButton(daily, "출석 보상", _armory.CanClaimDaily))
                _worldPanel = WorldPanel.Daily;
            string[] tabs = { "임무", "타워", "상점", "소환", "도감", "이어서" };
            Fill(new Rect(center - 289f, hud.Height - 73f, 578f, 68f), Ink, 13f);
            for (int i = 0; i < tabs.Length; i++)
            {
                if (!WorldButton(new Rect(center - 280f + i * 94f, hud.Height - 64f, 89f, 49f), tabs[i], i == 5)) continue;
                if (i == 5)
                {
                    _selectedStage = unlocked;
                    _chapter = unlocked / Campaign.StagesPerChapter;
                    UpdateBackdrop();
                    _worldPanel = WorldPanel.Stage;
                }
                else _worldPanel = (WorldPanel)((int)WorldPanel.Missions + i);
                _armoryMessage = null;
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                int index = start + i;
                int stars = Campaign.Stars(index);
                Vector2 pos = nodes[i];
                Rect token = new(pos.x - 24f, pos.y - 24f, 48f, 48f);
                if (index == unlocked)
                    Image(Inset(token, -13f), "Glow", new Color(.29f, 1f, .87f, .85f));
                Image(token, "StageMedal", index <= unlocked ? Color.white : new Color(.63f, .69f, .76f));
                Label(token, (index + 1).ToString(), _center, Cream);
                if (stars > 0) DrawStars(new Rect(pos.x - 22f, pos.y - 32f, 44f, 15f), stars);
                if (Hit(token, true))
                {
                    _selectedStage = index;
                    _worldPanel = WorldPanel.Stage;
                }
            }
            GUI.enabled = enabled;
            if (_worldPanel != WorldPanel.None) DrawWorldPanel(hud, unlocked);
        }

        private Vector2 ProjectMapPoint(Vector2 uv, BattleLayout hud)
        {
            Vector3 size = _background.sprite.bounds.size;
            Vector3 mapPoint = new((uv.x - .5f) * size.x, (.5f - uv.y) * size.y);
            Vector3 projected = _camera.WorldToScreenPoint(_background.transform.TransformPoint(mapPoint));
            return hud.ToHud(projected);
        }

        private void OpenRegion(int chapter)
        {
            _chapter = chapter;
            _selectedStage = chapter * Campaign.StagesPerChapter;
            UpdateBackdrop();
        }

        private static void DrawMapLink(Vector2 from, Vector2 to, bool unlocked)
        {
            Matrix4x4 saved = GUI.matrix;
            Vector2 delta = to - from;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            Fill(new Rect(from.x, from.y - 5f, delta.magnitude + 2f, 10f), new Color(.22f, .17f, .11f, .85f), 4f);
            Fill(new Rect(from.x, from.y - 2.5f, delta.magnitude, 5f), unlocked ? Gold : new Color(.64f, .59f, .49f), 2f);
            GUI.matrix = saved;
        }

        private void DrawWorldPanel(BattleLayout hud, int unlocked)
        {
            Shade(hud);
            if (_worldPanel == WorldPanel.Daily)
            {
                DrawDailyRewards(hud);
                return;
            }
            if (_worldPanel >= WorldPanel.Towers)
            {
                DrawArmoryPanel(hud);
                return;
            }
            var frame = new Rect(hud.Width * .5f - 216f, hud.Height * .5f - 179f, 432f, 358f);
            WorldFrame(frame);
            if (WorldButton(new Rect(frame.xMax - 56f, frame.y + 13f, 40f, 33f), "X"))
            {
                _worldPanel = WorldPanel.None;
                return;
            }
            Rect heading = new(frame.x + 24f, frame.y + 15f, frame.width - 93f, 34f);
            if (_worldPanel == WorldPanel.Stage)
            {
                DrawStageCard(frame, heading, unlocked);
            }
            else if (_worldPanel == WorldPanel.Missions)
            {
                Label(heading, "임무 기록", _heading, Gold);
                DrawMissionHistory(frame);
            }

        }

        private void DrawStageCard(Rect frame, Rect heading, int unlocked)
        {
            CampaignStage stage = Campaign.Stages[_selectedStage];
            Label(heading, $"스테이지 {_selectedStage + 1}", _heading, Gold);
            Rect map = new(frame.x + 28f, frame.y + 53f, 376f, 140f);
            Panel(map, Ink, Gold);
            Image(Inset(map, 5f), Campaign.Backdrop(_selectedStage), StageTint(_selectedStage), ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(Inset(map, 7f), RoutePreview(_selectedStage), ScaleMode.StretchToFill, true);
            DrawStars(new Rect(map.x + 9f, map.y + 5f, 82f, 26f), Campaign.Stars(_selectedStage));
            Label(new Rect(frame.x + 30f, frame.y + 194f, 368f, 25f), stage.Title, _center, Cream);
            Label(new Rect(frame.x + 30f, frame.y + 220f, 368f, 22f), stage.Objective, _center, Gold);
            int icons = 0;
            var shown = new HashSet<string>();
            foreach (var wave in stage.Waves)
                foreach (var group in wave.groups)
                {
                    string art = BossBloomBehaviour.Artwork(group.bossType) ?? (group.bloomType switch
                    {
                        BloomType.Lead => _selectedStage >= 3 ? "StormBloom" : "Armored",
                        BloomType.Ceramic => _selectedStage >= 6 ? "CrystalBloom" : "Ceramic",
                        _ => "Bloom"
                    });
                    if (icons >= 4 || !shown.Add(art)) continue;
                    var portrait = new Rect(frame.x + 98f + icons++ * 60f, frame.y + 246f, 47f, 46f);
                    Panel(portrait, Ink, Rim);
                    Image(Inset(portrait, 4f), art, Color.white);
                }

            if (WorldButton(new Rect(frame.x + 118f, frame.yMax - 60f, 196f, 48f),
                _selectedStage <= unlocked ? "전투 시작" : "이전 임무를 완료하세요", true, _selectedStage <= unlocked))
                OpenStage(_selectedStage);
        }

        private void DrawMissionHistory(Rect frame)
        {
            int start = _chapter * Campaign.StagesPerChapter;
            for (int i = 0; i < Campaign.StagesPerChapter; i++)
            {
                int index = start + i;
                int stars = Campaign.Stars(index);
                float x = frame.x + 24f + i % 2 * 195f;
                float y = frame.y + 55f + i / 2 * 54f;
                var row = new Rect(x, y, 188f, 44f);
                Panel(row, Ink, stars > 0 ? Gold : Rim);
                Image(new Rect(x + 5f, y + 5f, 32f, 32f), stars > 0 ? "GoldStar" : "QuestChest", Color.white);
                Label(new Rect(x + 37f, y + 4f, 147f, 36f),
                    $"{index + 1}단계  {(stars > 0 ? "미션 완료" : "미완료")}", _body, Cream);
            }
        }

        private Texture2D RoutePreview(int index)
        {
            if (_routePreviews.TryGetValue(index, out Texture2D preview)) return preview;
            const int width = 160, height = 66;
            var pixels = new Color32[width * height];
            Vector3[] route = RouteForStage(index);
            for (int segment = 0; segment < route.Length - 1; segment++)
                for (int sample = 0; sample <= 30; sample++)
                {
                    Vector3 point = PathManager.EvaluateCatmullRom(route[Mathf.Max(0, segment - 1)],
                        route[segment], route[segment + 1], route[Mathf.Min(route.Length - 1, segment + 2)], sample / 30f);
                    int x = Mathf.RoundToInt(Mathf.InverseLerp(-8.2f, 5.1f, point.x) * (width - 1));
                    int y = Mathf.RoundToInt(Mathf.InverseLerp(-3.7f, 3.7f, point.y) * (height - 1));
                    for (int dy = -2; dy <= 2; dy++)
                        for (int dx = -2; dx <= 2; dx++)
                            if (dx * dx + dy * dy <= 5 && x + dx >= 0 && x + dx < width && y + dy >= 0 && y + dy < height)
                                pixels[(y + dy) * width + x + dx] = new Color32(255, 222, 137, 235);
                }
            preview = new Texture2D(width, height, TextureFormat.RGBA32, false);
            preview.SetPixels32(pixels);
            preview.Apply(false, true);
            _routePreviews.Add(index, preview);
            return preview;
        }

        private void DrawStars(Rect rect, int stars)
        {
            for (int i = 0; i < 3; i++)
                Image(new Rect(rect.x + rect.width / 3f * i, rect.y, rect.width / 3f, rect.height), "GoldStar",
                    i < stars ? Color.white : new Color(.40f, .42f, .48f, .76f));
        }

        private void WorldFrame(Rect rect)
        {
            Image(rect, "WoodFrame", Color.white, ScaleMode.StretchToFill);
            Fill(Inset(rect, 11f), new Color(.12f, .08f, .055f, .82f), 10f);
        }

        private bool WorldButton(Rect rect, string text, bool gold = false, bool enabled = true)
        {
            Image(rect, gold ? "GoldButton" : "BlueButton", enabled ? Color.white : new Color(.54f, .58f, .61f),
                ScaleMode.StretchToFill);
            Label(rect, text, _center, gold && enabled ? new Color(.26f, .12f, .04f) : Cream);
            return Hit(rect, enabled);
        }
    }
}
