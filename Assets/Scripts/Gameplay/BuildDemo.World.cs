using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private enum WorldPanel { None, Stage, Missions, Towers, Shop, Summon, Bestiary, Daily, Services, Mail, Profile, Prep, Patrol, Runes, Treasure, Skins, Achievements, Forge, Tech, Leaderboard }
        private WorldPanel _worldPanel;
        private readonly Dictionary<int, Texture2D> _routePreviews = new();
        private static readonly Vector2[] ForestMedals =
        {
            new(.076f, .806f), new(.157f, .737f), new(.201f, .649f), new(.275f, .583f), new(.387f, .552f),
            new(.429f, .484f), new(.537f, .453f), new(.605f, .362f), new(.721f, .335f), new(.837f, .275f)
        };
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
            DrawHomeHeader(hud, center);
            int unlocked = Campaign.LastUnlocked;
            int start = _chapter * Campaign.StagesPerChapter;
            Vector2[] pathAnchors = _chapter == 0 ? ForestMedals : _chapter == 2 ? DesertMedals : null;
            Vector2[] nodes = new Vector2[Campaign.StagesPerChapter];
            for (int i = 0; i < nodes.Length; i++)
            {
                float fraction = i / (float)(nodes.Length - 1);
                nodes[i] = pathAnchors != null ? ProjectMapPoint(pathAnchors[i], hud) :
                    new Vector2(Mathf.Lerp(111f, hud.Width - 113f, fraction),
                    hud.Height * (.70f - .36f * fraction) + Mathf.Sin(fraction * 7.7f + _chapter * .27f) * 36f);
                if (i > 0 && pathAnchors == null) DrawMapLink(nodes[i - 1], nodes[i], start + i <= unlocked);
            }

            DrawHomeParty(hud);
            DrawHomeNavigation(hud, unlocked);

            for (int i = 0; i < nodes.Length; i++)
            {
                int index = start + i;
                int stars = Campaign.Stars(index);
                Vector2 pos = nodes[i];
                Rect token = new(pos.x - 22f, pos.y - 22f, 44f, 44f);
                if (index == unlocked)
                    Image(Inset(token, -16f), "Glow", new Color(.64f, 1f, .85f, .93f));
                Color tint = index > unlocked ? new Color(.68f, .70f, .74f) :
                    index == unlocked ? Color.white : new Color(1f, .85f, .57f);
                Image(token, "StageMedal", tint);
                Label(token, (index + 1).ToString(), _center, Cream);
                if (index <= unlocked) DrawStars(new Rect(pos.x - 23f, pos.y - 30f, 46f, 13f), stars);
                if (Hit(token, true))
                {
                    _selectedStage = index;
                    _worldPanel = WorldPanel.Stage;
                }
            }
            GUI.enabled = enabled;
            if (_worldPanel != WorldPanel.None) DrawWorldPanel(hud, unlocked);
        }

        private void DrawHomeHeader(BattleLayout hud, float center)
        {
            var title = new Rect(center - 169f, 5f, 338f, 54f);
            Image(title, "ArmoryPlaque", Color.white, ScaleMode.StretchToFill);
            Label(title, "Astral Guardians", _title, Gold);
            DrawWallet(center - 92f, 60f);
            if (WorldButton(new Rect(11f, 12f, 89f, 34f), "프로필"))
                _worldPanel = WorldPanel.Profile;
            if (WorldButton(new Rect(11f, 53f, 89f, 36f), "출석 보상", _armory.Notices && _armory.CanClaimDaily))
                _worldPanel = WorldPanel.Daily;
            if (!_capturePending && WorldButton(new Rect(108f, 12f, 80f, 34f), "화면 캡처"))
                RequestCapture();
            if (!_capturePending && WorldButton(new Rect(108f, 53f, 80f, 36f), "시작 화면"))
                ShowLaunchSplash();
            if (WorldButton(new Rect(hud.Width - 115f, 12f, 104f, 34f), "메뉴"))
                _worldPanel = WorldPanel.Services;
            if (WorldButton(new Rect(hud.Width - 115f, 53f, 104f, 36f), "명예의 전당"))
            {
                _rankPage = 0;
                _worldPanel = WorldPanel.Leaderboard;
            }
        }

        private void DrawHomeParty(BattleLayout hud)
        {
            float focus = hud.Width * .5f;
            float baseline = hud.Height - 76f;
            float sway = Mathf.Sin(Time.unscaledTime * 2f) * 2f;
            Image(new Rect(focus - 111f, baseline - 71f, 222f, 81f), "DisplayPedestal", Color.white);
            Image(new Rect(focus - 97f, baseline - 153f + sway, 115f, 115f), CurrentHeroArt(), Color.white);
            Image(new Rect(focus - 2f, baseline - 140f - sway, 100f, 103f), "Archer", Color.white);
        }

        private void DrawHomeNavigation(BattleLayout hud, int unlocked)
        {
            float center = hud.Width * .5f;
            var region = new Rect(46f, 103f, 142f, 34f);
            Panel(region, Ink, Gold);
            Label(region, Campaign.Chapters[_chapter], _center, Cream);
            if (WorldButton(new Rect(9f, region.y, 34f, 34f), "<", enabled: _chapter > 0)) OpenRegion(_chapter - 1);
            if (WorldButton(new Rect(region.xMax + 3f, region.y, 34f, 34f), ">",
                enabled: _chapter + 1 < Campaign.Chapters.Length)) OpenRegion(_chapter + 1);

            var nav = new Rect(center - 125f, hud.Height - 64f, 250f, 61f);
            Image(nav, "ArmoryPlaque", Color.white, ScaleMode.StretchToFill);
            if (HomeTab(new Rect(nav.x + 6f, nav.y + 4f, 77f, 51f), "영웅", CurrentHeroArt(), true))
            {
                _summonPage = SummonPage.Roster;
                _worldPanel = WorldPanel.Summon;
            }
            if (HomeTab(new Rect(nav.x + 87f, nav.y + 4f, 77f, 51f), "타워", "Cannon", false))
                _worldPanel = WorldPanel.Towers;
            if (HomeTab(new Rect(nav.x + 168f, nav.y + 4f, 77f, 51f), "상점", "QuestChest", false))
                _worldPanel = WorldPanel.Shop;

            if (WorldButton(new Rect(hud.Width - 190f, hud.Height - 58f, 176f, 48f), "전투 준비", true))
            {
                _selectedStage = unlocked;
                _chapter = unlocked / Campaign.StagesPerChapter;
                _plannedBoosters = 0;
                _armoryMessage = null;
                UpdateBackdrop();
                _worldPanel = WorldPanel.Prep;
            }
        }

        private bool HomeTab(Rect rect, string caption, string art, bool gold)
        {
            Image(rect, gold ? "GoldButton" : "BlueButton", Color.white, ScaleMode.StretchToFill);
            Image(new Rect(rect.center.x - 20f, rect.y - 9f, 40f, 40f), art, Color.white);
            Label(new Rect(rect.x, rect.y + 29f, rect.width, 18f), caption, _center, gold ? Ink : Cream);
            return Hit(rect, true);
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
            Shade();
            if (_worldPanel == WorldPanel.Daily)
            {
                DrawDailyRewards(hud);
                return;
            }
            if (_worldPanel >= WorldPanel.Services || _worldPanel == WorldPanel.Missions)
            {
                DrawServicePanel(hud);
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
                    string art = BossBloomBehaviour.Artwork(group.bossType) ??
                        BloomEntity.ArtworkFor(group.bloomType, _selectedStage, group.isCamo);
                    if (icons >= 4 || !shown.Add(art)) continue;
                    var portrait = new Rect(frame.x + 98f + icons++ * 60f, frame.y + 246f, 47f, 46f);
                    Panel(portrait, Ink, Rim);
                    Image(Inset(portrait, 4f), art, Color.white);
                }

            if (WorldButton(new Rect(frame.x + 118f, frame.yMax - 60f, 196f, 48f),
                _selectedStage <= unlocked ? "전투 준비" : "이전 스테이지를 완료하세요.", true, _selectedStage <= unlocked))
            {
                _plannedBoosters = 0;
                _worldPanel = WorldPanel.Prep;
            }
        }

        private Texture2D RoutePreview(int index)
        {
            if (_routePreviews.TryGetValue(index, out Texture2D preview)) return preview;
            const int width = 384, height = 168;
            const float radius = 4.8f;
            var coverage = new byte[width * height];
            Vector3[] route = RouteForStage(index);
            for (int segment = 0; segment < route.Length - 1; segment++)
                for (int sample = 0; sample <= 90; sample++)
                {
                    Vector3 point = PathManager.EvaluateCatmullRom(route[Mathf.Max(0, segment - 1)],
                        route[segment], route[segment + 1], route[Mathf.Min(route.Length - 1, segment + 2)], sample / 90f);
                    float x = Mathf.Lerp(7f, width - 8f, Mathf.InverseLerp(-8.2f, 5.1f, point.x));
                    float y = Mathf.Lerp(7f, height - 8f, Mathf.InverseLerp(-3.7f, 3.7f, point.y));
                    for (int dy = -6; dy <= 6; dy++)
                        for (int dx = -6; dx <= 6; dx++)
                        {
                            int px = (int)x + dx;
                            int py = (int)y + dy;
                            float distance = new Vector2(px - x, py - y).magnitude;
                            byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + .5f - distance) * 240f);
                            int pixel = py * width + px;
                            if (alpha > coverage[pixel]) coverage[pixel] = alpha;
                        }
                }

            var pixels = new Color32[coverage.Length];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 223, 155, coverage[i]);
            preview = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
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
            Fill(Inset(rect, 8f), new Color(.43f, .26f, .15f, .94f), 8f);
            Fill(Inset(rect, 9.5f), new Color(.13f, .087f, .071f, .97f), 7f);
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
