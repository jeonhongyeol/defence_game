using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private enum WorldPanel { None, Stage, Missions, Towers, Shop, Summon, Bestiary, Daily, Services, Mail, Profile, Prep, Patrol, Runes, Treasure, Skins, Achievements, Forge, Tech, Leaderboard, SeasonPass, Inventory }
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

        // Positions follow the trails painted into each chapter map.
        private static readonly Vector2[][] WorldMapMedals =
        {
            ForestMedals,
            new Vector2[] { new(.08f, .47f), new(.17f, .42f), new(.26f, .46f), new(.35f, .54f), new(.44f, .50f),
                new(.53f, .47f), new(.62f, .47f), new(.71f, .53f), new(.80f, .56f), new(.91f, .45f) },
            DesertMedals,
            new Vector2[] { new(.08f, .63f), new(.17f, .52f), new(.24f, .44f), new(.34f, .56f), new(.44f, .60f),
                new(.54f, .54f), new(.64f, .50f), new(.74f, .55f), new(.84f, .51f), new(.91f, .44f) },
            new Vector2[] { new(.08f, .50f), new(.17f, .48f), new(.26f, .56f), new(.36f, .61f), new(.46f, .56f),
                new(.55f, .49f), new(.64f, .53f), new(.74f, .56f), new(.85f, .52f), new(.92f, .44f) },
            new Vector2[] { new(.08f, .49f), new(.17f, .44f), new(.26f, .52f), new(.36f, .57f), new(.46f, .53f),
                new(.55f, .48f), new(.64f, .49f), new(.75f, .56f), new(.84f, .52f), new(.92f, .44f) },
            new Vector2[] { new(.09f, .62f), new(.18f, .58f), new(.27f, .52f), new(.36f, .50f), new(.46f, .52f),
                new(.55f, .47f), new(.65f, .43f), new(.74f, .47f), new(.84f, .43f), new(.91f, .36f) },
            new Vector2[] { new(.09f, .61f), new(.18f, .56f), new(.28f, .60f), new(.36f, .53f), new(.46f, .46f),
                new(.55f, .43f), new(.64f, .46f), new(.74f, .52f), new(.83f, .47f), new(.91f, .39f) },
            new Vector2[] { new(.09f, .57f), new(.18f, .52f), new(.28f, .47f), new(.37f, .49f), new(.46f, .44f),
                new(.55f, .41f), new(.64f, .44f), new(.73f, .48f), new(.82f, .44f), new(.91f, .38f) },
            new Vector2[] { new(.09f, .63f), new(.18f, .56f), new(.28f, .53f), new(.37f, .58f), new(.46f, .52f),
                new(.55f, .45f), new(.64f, .47f), new(.73f, .51f), new(.83f, .46f), new(.91f, .37f) }
        };

        private void DrawStageSelect(BattleLayout hud)
        {
            bool showPanel = _worldPanel != WorldPanel.None;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !showPanel;
            float center = hud.Width * .5f;
            int unlocked = Campaign.LastUnlocked;
            int start = _chapter * Campaign.StagesPerChapter;
            bool illustratedTrail = _chapter == 0 || _chapter == 2;
            Vector2[] anchors = WorldMapMedals[_chapter];
            var nodes = new Vector2[anchors.Length];
            float left = float.PositiveInfinity;
            float right = float.NegativeInfinity;
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i] = ProjectMapPoint(anchors[i], hud);
                left = Mathf.Min(left, nodes[i].x);
                right = Mathf.Max(right, nodes[i].x);
            }

            const float markerMargin = 32f;
            for (int i = 0; i < nodes.Length; i++)
            {
                if (left < markerMargin || right > hud.Width - markerMargin)
                    nodes[i].x = Mathf.Lerp(Mathf.Max(left, markerMargin), Mathf.Min(right, hud.Width - markerMargin),
                        Mathf.InverseLerp(left, right, nodes[i].x));
                nodes[i].y = Mathf.Clamp(nodes[i].y, 149f, hud.Height - 76f);
            }
            if (!illustratedTrail) DrawMapRoute(nodes, start, unlocked);

            DrawHomeHeader(hud, center);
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
            TitlePlaque(new Rect(center - 137f, 8f, 274f, 47f), "Astral Guardians");
            DrawWallet(center - 94f, 57f);
            if (WorldButton(new Rect(hud.Width - 172f, 11f, 94f, 32f), "인벤토리"))
                OpenInventory(WorldPanel.None);
            if (WorldButton(new Rect(hud.Width - 72f, 11f, 59f, 32f), "메뉴"))
            {
                _armoryMessage = null;
                _worldPanel = WorldPanel.Services;
            }
        }

        private void DrawHomeParty(BattleLayout hud)
        {
            float focus = hud.Width * .5f;
            float baseline = hud.Height - 76f;
            float scale = _chapter == 0 || _chapter == 2 ? 1f : .70f;
            float sway = Mathf.Sin(Time.unscaledTime * 2f) * 2f;
            Image(new Rect(focus - 111f * scale, baseline - 71f * scale, 222f * scale, 81f * scale), "DisplayPedestal", Color.white);
            Image(new Rect(focus - 97f * scale, baseline - 153f * scale + sway, 115f * scale, 115f * scale), CurrentHeroArt(), Color.white);
            Image(new Rect(focus - 2f * scale, baseline - 140f * scale - sway, 100f * scale, 103f * scale), "Silvia", Color.white);
        }

        private void DrawHomeNavigation(BattleLayout hud, int unlocked)
        {
            var region = new Rect(41f, hud.Height - 48f, 119f, 33f);
            DrawHudTag(region);
            Label(Inset(region, 4f), Campaign.Chapters[_chapter], _center, Cream);
            if (_chapter > 0 && WorldButton(new Rect(11f, region.y, 29f, region.height), "<"))
                OpenRegion(_chapter - 1);
            if (_chapter + 1 < Campaign.Chapters.Length &&
                WorldButton(new Rect(region.xMax, region.y, 29f, region.height), ">"))
                OpenRegion(_chapter + 1);

            DrawArmoryTabs(hud, hud.Height - 60f);

            if (WorldButton(new Rect(hud.Width - 174f, hud.Height - 63f, 160f, 51f), "PLAY", true, style: _title))
            {
                _selectedStage = unlocked;
                _chapter = unlocked / Campaign.StagesPerChapter;
                _plannedBoosters = 0;
                _armoryMessage = null;
                UpdateBackdrop();
                _worldPanel = WorldPanel.Prep;
            }
        }

        private void DrawArmoryTabs(BattleLayout hud, float y)
        {
            var nav = new Rect(hud.Width * .5f - 135f, y - 3f, 270f, 51f);
            Image(nav, "ArmoryPlaque", Color.white, ScaleMode.StretchToFill);
            bool heroes = _worldPanel != WorldPanel.Towers && _worldPanel != WorldPanel.Shop;
            if (HomeTab(new Rect(nav.x + 5f, y, 83f, 43f), "HEROES", "HeroCrest", heroes))
            {
                _rosterHero = (int)_armory.SelectedHero;
                _summonPage = SummonPage.Roster;
                _armoryMessage = null;
                _worldPanel = WorldPanel.Summon;
            }
            if (HomeTab(new Rect(nav.x + 94f, y, 83f, 43f), "TOWERS", "Cannon", _worldPanel == WorldPanel.Towers))
            {
                _armoryMessage = null;
                _worldPanel = WorldPanel.Towers;
            }
            if (HomeTab(new Rect(nav.x + 183f, y, 83f, 43f), "SHOP", "QuestChest", _worldPanel == WorldPanel.Shop))
            {
                _armoryMessage = null;
                _worldPanel = WorldPanel.Shop;
            }
        }

        private bool HomeTab(Rect rect, string caption, string art, bool gold)
        {
            Image(rect, gold ? "GoldButton" : "BlueButton", Color.white, ScaleMode.StretchToFill);
            Image(new Rect(rect.center.x - 17f, rect.y - 14f, 34f, 34f), art, Color.white);
            var name = new Rect(rect.x, rect.y + 16f, rect.width, 21f);
            Label(name, caption, _center, gold ? Ink : Cream);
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

        private static void DrawMapRoute(Vector2[] nodes, int start, int unlocked)
        {
            for (int i = 0; i < nodes.Length - 1; i++)
                DrawTrailSegment(nodes[Mathf.Max(0, i - 1)], nodes[i], nodes[i + 1],
                    nodes[Mathf.Min(nodes.Length - 1, i + 2)], start + i + 1 <= unlocked);
        }

        private static void DrawTrailSegment(Vector2 before, Vector2 from, Vector2 to, Vector2 after, bool unlocked)
        {
            if (Event.current.type != EventType.Repaint) return;

            Color tint = unlocked ? Gold : new Color(.74f, .85f, .87f, .88f);
            int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / 12f);
            for (int i = 1; i < steps; i++)
            {
                Vector3 point = PathManager.EvaluateCatmullRom(before, from, to, after, i / (float)steps);
                Fill(new Rect(point.x - 3.6f, point.y - 3.6f, 7.2f, 7.2f), Ink, 3.6f);
                Fill(new Rect(point.x - 2.1f, point.y - 2.1f, 4.2f, 4.2f), tint, 2.1f);
            }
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
            Image(Inset(map, 5f), Campaign.Backdrop(_selectedStage), Color.white, ScaleMode.ScaleAndCrop);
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
            if (Event.current.type != EventType.Repaint) return;
            const float sourceX = .105f, sourceY = .17f;
            float edge = Mathf.Min(16f, rect.width * .23f, rect.height * .23f);
            Texture2D texture = _art.Texture("CampaignPanel");
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 3; column++)
                {
                    var slice = new Rect(rect.x + (column == 0 ? 0f : column == 1 ? edge : rect.width - edge),
                        rect.y + (row == 0 ? 0f : row == 1 ? edge : rect.height - edge),
                        column == 1 ? rect.width - edge * 2f : edge,
                        row == 1 ? rect.height - edge * 2f : edge);
                    var uv = new Rect(column == 0 ? 0f : column == 1 ? sourceX : 1f - sourceX,
                        row == 0 ? 1f - sourceY : row == 1 ? sourceY : 0f,
                        column == 1 ? 1f - 2f * sourceX : sourceX,
                        row == 1 ? 1f - 2f * sourceY : sourceY);
                    GUI.DrawTextureWithTexCoords(slice, texture, uv);
                }
            Fill(Inset(rect, edge), new Color(.13f, .085f, .067f, .29f), 3f);
        }

        private void TitlePlaque(Rect rect, string caption, string art = "ShowcaseTitle")
        {
            Image(rect, art, Color.white, ScaleMode.StretchToFill);
            Rect face = Inset(rect, 8f);
            Rect shadow = face;
            shadow.y += 1.5f;
            Label(shadow, caption, _title, new Color(.12f, .065f, .04f));
            Label(face, caption, _title, Gold);
        }

        private void PaintedCard(Rect rect, Color tone, bool focus = false)
        {
            if (focus && !_armory.LowEffects)
                Image(Inset(rect, -10f), "Glow", new Color(1f, .69f, .19f, .64f), ScaleMode.StretchToFill);
            Fill(rect, new Color(.15f, .09f, .06f), 9f);
            Fill(Inset(rect, 1.3f), focus ? Gold : new Color(.64f, .51f, .38f), 8f);
            Fill(Inset(rect, 3.4f), Color.Lerp(tone, Ink, .28f), 6f);
            Image(new Rect(rect.x + 5f, rect.y + 4f, rect.width - 10f, rect.height * .62f),
                "Glow", new Color(tone.r, tone.g, tone.b, .72f), ScaleMode.StretchToFill);
        }

        private bool WorldButton(Rect rect, string text, bool gold = false, bool enabled = true, GUIStyle style = null, string art = null)
        {
            Image(rect, art ?? (gold ? "ActionGold" : "ActionBlue"), enabled ? Color.white : new Color(.54f, .58f, .61f),
                ScaleMode.StretchToFill);
            Label(rect, text, style ?? _center, gold && enabled && art == null ? new Color(.26f, .12f, .04f) : Cream);
            return Hit(rect, enabled);
        }
    }
}
