using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private static readonly string[] RankingTabs = { "캠페인", "보스전", "별 3개" };
        private static readonly string[] Crowns = { "CrownGold", "CrownSilver", "CrownBronze" };
        private readonly List<int> _rankedStages = new();
        private int _rankMode, _rankPage;
        private bool _rankLoaded;
        private int _enemyCategory, _enemySelection;

        private void DrawLeaderboard(Rect frame)
        {
            if (!_rankLoaded) RefreshRanks();
            Label(new Rect(frame.x, frame.y - 3f, frame.width, 22f), $"{_armory.Nickname} · 이 기기에 저장된 최고 기록", _center, Cream);
            for (int i = 0; i < RankingTabs.Length; i++)
                if (WorldButton(new Rect(frame.x + 83f + i * 160f, frame.y + 22f, 151f, 34f), RankingTabs[i], i == _rankMode))
                {
                    _rankMode = i;
                    _rankPage = 0;
                    RefreshRanks();
                }

            if (_rankedStages.Count == 0)
            {
                Image(new Rect(frame.center.x - 68f, frame.y + 74f, 136f, 115f), "Trophy", Color.white);
                Label(new Rect(frame.x, frame.y + 202f, frame.width, 40f), "스테이지를 완료하면 기록이 표시됩니다.", _center, Cream);
                return;
            }

            bool soloRecord = _rankedStages.Count == 1;
            for (int position = 0; position < 3 && position < _rankedStages.Count; position++)
            {
                int stage = _rankedStages[position];
                float x = frame.x + 79f + (position == 0 ? 162f : position == 1 ? 0f : 324f);
                float y = frame.y + (position == 0 ? 59f : 73f);
                var card = soloRecord ? new Rect(frame.center.x - 151f, frame.y + 70f, 302f, 227f) :
                    new Rect(x, y + 7f, 151f, 107f);
                Panel(card, Ink, position == 0 ? Gold : Rim);
                float artHeight = soloRecord ? 123f : 43f;
                Image(new Rect(card.center.x - 22.5f, card.y + 2f, 45f, 30f), Crowns[position], Color.white);
                Image(new Rect(card.x + 12f, card.y + 31f, card.width - 24f, artHeight),
                    Campaign.Backdrop(stage), Color.white, ScaleMode.ScaleAndCrop);
                Label(new Rect(card.x + 5f, card.y + 31f + artHeight, card.width - 10f, 18f),
                    $"{position + 1}위 · 스테이지 {stage + 1}", _center, Cream);
                if (soloRecord)
                    Label(new Rect(card.x + 12f, card.y + 174f, card.width - 24f, 21f),
                        Campaign.Stages[stage].Title, _center, Gold);
                float starY = soloRecord ? card.yMax - 27f : card.yMax - 15f;
                DrawStars(new Rect(card.center.x - 27f, starY, 54f, soloRecord ? 21f : 13f), Campaign.Stars(stage));
            }

            if (_rankedStages.Count <= 3) return;

            int first = 3 + _rankPage * 3;
            for (int row = 0; row < 3 && first + row < _rankedStages.Count; row++)
            {
                int index = first + row;
                int stage = _rankedStages[index];
                var line = new Rect(frame.x + 19f, frame.y + 191f + row * 31f, frame.width - 38f, 28f);
                Panel(line, Ink, Rim);
                Label(new Rect(line.x + 7f, line.y + 1f, 95f, 25f), $"{index + 1}위 · 스테이지 {stage + 1}", _body, Gold);
                Label(new Rect(line.x + 104f, line.y + 1f, 335f, 25f), Campaign.Stages[stage].Title, _body, Cream);
                int time = _armory.BattleTime(stage);
                Label(new Rect(line.xMax - 132f, line.y, 127f, 27f),
                    time > 0 ? $"별 {Campaign.Stars(stage)}개 · {time / 10f:0.0}초" : $"별 {Campaign.Stars(stage)}개 · 기존 기록", _center, Gold);
            }
            if (WorldButton(new Rect(frame.center.x - 118f, frame.y + 284f, 109f, 30f), "이전", enabled: _rankPage > 0))
                _rankPage--;
            if (WorldButton(new Rect(frame.center.x + 9f, frame.y + 284f, 109f, 30f), "다음",
                enabled: first + 3 < _rankedStages.Count))
                _rankPage++;
        }

        private void RefreshRanks()
        {
            _rankLoaded = true;
            _rankedStages.Clear();
            for (int stage = 0; stage < Campaign.Stages.Length; stage++)
            {
                int stars = Campaign.Stars(stage);
                if (stars == 0 || (_rankMode == 1 && !Campaign.Stages[stage].HasBoss) ||
                    (_rankMode == 2 && stars < 3)) continue;
                _rankedStages.Add(stage);
            }
            _rankedStages.Sort((left, right) =>
            {
                int stars = Campaign.Stars(right).CompareTo(Campaign.Stars(left));
                if (stars != 0) return stars;
                int a = _armory.BattleTime(left), b = _armory.BattleTime(right);
                int time = (a > 0 ? a : int.MaxValue).CompareTo(b > 0 ? b : int.MaxValue);
                return time != 0 ? time : right.CompareTo(left);
            });
        }

        private readonly struct EnemyEntry
        {
            public readonly string Name, Art, Key, Vitality, Speed, Defense, Hint, Counter;
            public readonly Color Tint;
            public EnemyEntry(string name, string art, string key, BloomType type, string defense, string hint, string counter)
                : this(name, art, key, BloomEntity.StatsFor(type).health.ToString(),
                    BloomEntity.StatsFor(type).speed.ToString("0.##"), defense, hint, counter)
            {
            }

            public EnemyEntry(string name, string art, string key, string vitality, string speed, string defense,
                string hint, string counter, Color? tint = null)
            {
                Name = name;
                Art = art;
                Key = key;
                Vitality = vitality;
                Speed = speed;
                Defense = defense;
                Hint = hint;
                Counter = counter;
                Tint = tint ?? Color.white;
            }
        }

        private static readonly string[] EnemyTabs = { "풍선", "지역별 몬스터", "보스" };
        private static readonly EnemyEntry[][] FieldGuide =
        {
            new EnemyEntry[]
            {
                new("붉은 침식체", "BalloonRed", "Bloom:Red", BloomType.Red, "일반", "한 겹으로 이루어진 기본 침식체입니다.", "Archer"),
                new("푸른 침식체", "BalloonBlue", "Bloom:Blue", BloomType.Blue, "일반", "외피가 깨지면 붉은 침식체로 바뀝니다.", "Archer"),
                new("녹색 침식체", "BalloonGreen", "Bloom:Green", BloomType.Green, "일반", "외피가 깨지면 푸른 침식체로 바뀝니다.", "FrostShot"),
                new("노란 침식체", "BalloonYellow", "Bloom:Yellow", BloomType.Yellow, "일반", "이동 속도가 빠릅니다. 빙결로 발을 묶으세요.", "FrostShot"),
                new("분홍 침식체", "BalloonPink", "Bloom:Pink", BloomType.Pink, "일반", "일반 침식체 중 가장 빠릅니다.", "FrostShot"),
                new("철갑 침식체", "BalloonBanded", "Armored", BloomType.Lead, "철갑", "화살·빙결 피해에 면역입니다. 포수나 마법사를 배치하세요.", "Cannon"),
                new("세라믹 침식체", "Ceramic", "Ceramic", BloomType.Ceramic, "분열", "외피가 깨지면 분홍 침식체 둘로 갈라집니다.", "ShellShot")
            },
            new EnemyEntry[]
            {
                new("늪지 슬라임", "SwampSlime", "SwampSlime", BloomEntity.StatsFor(BloomType.Green).health.ToString(),
                    $"{BloomEntity.StatsFor(BloomType.Green).speed:0.##}~{BloomEntity.StatsFor(BloomType.Yellow).speed:0.##}", "일반", "늪지의 녹색·노란 침식체입니다. 길목에 빙결술사를 세워 보세요.", "FrostShot"),
                new("늪지 망령", "SwampWisp", "SwampWisp", "외피에 따라 다름", "외피에 따라 다름", "은신 가능", "은신 망령은 은신을 감지하는 타워로 공격할 수 있습니다.", "Wizard"),
                new("장갑 게", "ReefCrab", "ReefCrab", $"{BloomEntity.StatsFor(BloomType.Lead).health}~{BloomEntity.StatsFor(BloomType.Ceramic).health}", "외피에 따라 다름", "철갑·분열", "산호초의 철갑형과 세라믹형이 있습니다. 포격으로 대응하세요.", "Cannon"),
                new("산호 해파리", "ReefJelly", "ReefJelly", "외피에 따라 다름", "외피에 따라 다름", "은신 가능", "은신 개체와 빠른 개체가 섞여 나타납니다.", "Wizard"),
                new("폭풍 철갑", "StormBloom", "StormBloom", BloomType.Lead, "철갑", "포격과 비전 공격으로 철갑을 뚫을 수 있습니다.", "ArcaneShot"),
                new("결정 세라믹", "CrystalBloom", "CrystalBloom", BloomType.Ceramic, "분열", "결정 외피 내부에 분홍 침식체가 숨어 있습니다.", "ShellShot")
            },
            new EnemyEntry[]
            {
                new("정찰 비행선", "Airship", "ScoutAirship", Campaign.ScoutHealth.ToString(), BossBloomBehaviour.SpeedFor(BossType.Scout).ToString("0.##"), "비행선", "격파하면 푸른 침식체 셋으로 갈라집니다.", "Cannon"),
                new("아이어노스", "Airship", "Airship", "스테이지별", BossBloomBehaviour.SpeedFor(BossType.Ironos).ToString("0.##"), "회복", "시간이 지나면 체력을 회복합니다. 화력을 집중하세요.", "CannonElite"),
                new("볼텍스", "StormShip", "StormShip", "스테이지별", BossBloomBehaviour.SpeedFor(BossType.Vortex).ToString("0.##"), "돌풍", "돌풍이 시작되면 이동 속도가 빨라지고 주변 타워의 공격 속도가 느려집니다.", "FrostShot"),
                new("글라키에스", "GlacierShip", "GlacierShip", "스테이지별", BossBloomBehaviour.SpeedFor(BossType.Glacies).ToString("0.##"), "빙결", "분열체를 부르고 가까운 타워를 얼립니다. 화력을 나눠 배치하세요.", "ShellShot"),
                new("화염룡 이그니스", "Ignis", "Ignis", "스테이지별", BossBloomBehaviour.SpeedFor(BossType.Ignis).ToString("0.##"), "화염", "불꽃으로 주변 타워의 공격 속도를 낮춥니다. 타워를 분산하세요.", "FrostShot")
            }
        };

        private void DrawBestiary(Rect frame)
        {
            for (int i = 0; i < EnemyTabs.Length; i++)
                if (WorldButton(new Rect(frame.x + i * 118f, frame.y, 111f, 37f), EnemyTabs[i], i == _enemyCategory))
                {
                    _enemyCategory = i;
                    _enemySelection = 0;
                }

            EnemyEntry[] entries = FieldGuide[_enemyCategory];
            int discovered = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                EnemyEntry enemy = entries[i];
                bool known = _armory.HasDiscovered(enemy.Key);
                if (known) discovered++;
                var card = new Rect(frame.x + 4f + i % 3 * 119f, frame.y + 44f + i / 3 * 81f, 111f, 76f);
                Panel(card, known ? new Color(.35f, .24f, .18f) : Ink, i == _enemySelection ? Gold : Rim);
                Image(new Rect(card.x + 19f, card.y + 4f, 73f, 49f), enemy.Art, known ? enemy.Tint : new Color(.11f, .13f, .16f));
                Label(new Rect(card.x, card.y + 51f, card.width, 23f), known ? enemy.Name : "미발견", _center, Cream);
                if (Hit(card, true)) _enemySelection = i;
            }

            EnemyEntry selected = entries[_enemySelection];
            bool available = _armory.HasDiscovered(selected.Key);
            var sheet = new Rect(frame.x + 369f, frame.y, 293f, 292f);
            WorldFrame(sheet);
            Label(new Rect(sheet.x + 12f, sheet.y + 9f, 269f, 26f),
                available ? selected.Name : $"발견한 적 {discovered}/{entries.Length}", _center, Gold);
            Image(new Rect(sheet.x + 35f, sheet.y + 40f, 223f, 118f), selected.Art,
                available ? selected.Tint : new Color(.11f, .14f, .18f));
            if (!available)
            {
                Label(new Rect(sheet.x + 16f, sheet.y + 177f, 261f, 46f), "전투에서 만나면 상세 정보를 볼 수 있습니다.", _center, Cream);
                return;
            }
            Label(new Rect(sheet.x + 8f, sheet.y + 164f, 277f, 22f),
                $"체력 {selected.Vitality} · 이동 속도 {selected.Speed} · {selected.Defense}", _center, Cream);
            Label(new Rect(sheet.x + 19f, sheet.y + 192f, 256f, 49f), selected.Hint, _body, Cream);
            Image(new Rect(sheet.x + 54f, sheet.y + 239f, 47f, 40f), selected.Counter, Color.white);
            Label(new Rect(sheet.x + 107f, sheet.y + 241f, 123f, 34f), "추천 대응 수단", _center, Gold);
        }
    }
}
