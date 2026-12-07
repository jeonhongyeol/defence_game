using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Gameplay
{
    internal sealed class CampaignStage
    {
        public readonly string Title;
        public readonly string Briefing;
        public readonly string Debrief;
        public readonly int Lives;
        public readonly int Gold;
        public int MinimumCore { get; set; } = 1;
        public bool HasBoss => Waves[^1].groups.Exists(group => group.bossType != BossType.None);
        public string Objective => HasBoss ? $"보스 격파 · 웨이브 {Waves.Count}회 방어" :
            MinimumCore > 1 ? $"코어 체력 {MinimumCore} 이상 유지 · 웨이브 {Waves.Count}회 방어" : $"웨이브 {Waves.Count}회 방어";
        public readonly List<WaveDefinition> Waves;

        public CampaignStage(string title, string briefing, string debrief, int lives, int gold,
            params WaveDefinition[] waves)
        {
            Title = title;
            Briefing = briefing;
            Debrief = debrief;
            Lives = lives;
            Gold = gold;
            Waves = new List<WaveDefinition>(waves);
            for (int i = 0; i < Waves.Count; i++) Waves[i].waveNumber = i + 1;
        }
    }

    internal static class Campaign
    {
        public const int StagesPerChapter = 10;
        internal const int ScoutHealth = 72;
        public static readonly string[] Chapters =
        {
            "새벽의 전초선", "안개 낀 늪지", "황금 오아시스", "빙하의 언덕", "잿불 분화구",
            "심해 산호초", "자수정 동굴", "하늘 정원", "별빛 성소", "황혼의 성채"
        };
        private static readonly string[] BattleRegions =
        {
            "Forest", "Swamp", "Oasis", "Tundra", "Crater", "Reef", "Cavern", "SkyGarden", "SanctumScene", "Citadel"
        };

        private static readonly string[] WorldMaps =
        {
            "WorldIslands", "WorldMaps/Swamp", "DesertIslands", "WorldMaps/Glacier", "WorldMaps/Volcanic",
            "WorldMaps/Reef", "WorldMaps/Cavern", "WorldMaps/SkyGarden", "WorldMaps/Sanctuary", "WorldMaps/Citadel"
        };

        private static readonly string[] Locations =
        {
            "전령의 길", "외곽 방벽", "빛의 샘", "룬 교차로", "수호자의 다리",
            "침식 관문", "잃어버린 제단", "정찰 기지", "코어의 문", "마지막 파수꾼"
        };

        public static string WorldMap(int chapter) => WorldMaps[chapter];
        internal static string BattleRegion(int chapter) => BattleRegions[chapter];

        public static string Backdrop(int stage) =>
            stage % StagesPerChapter == 0 ? BattleRegion(stage / StagesPerChapter) : $"StageScenes/Stage{stage + 1:000}";

        private static readonly CampaignStage[] Prologue =
        {
            new("꺼져 가는 봉화",
                "레오나가 쓰러진 전령에게서 마지막 봉화의 위치를 알아냈습니다. 코어를 지켜 피난민이 갈 길을 밝혀 주세요.",
                "봉화가 켜졌습니다. 피난민은 살아남았고, 전령의 지도에서 광산으로 이어지는 보급로가 드러났습니다.",
                35, 360,
                Wave(100, Group(BloomType.Red, 15, .32f),
                    Group(BloomType.Blue, 7, .26f), Group(BloomType.Red, 8, .33f)),
                Wave(115, Group(BloomType.Blue, 13, .26f), Group(BloomType.Green, 10, .23f),
                    Group(BloomType.Red, 8, .30f)),
                Wave(130, Group(BloomType.Green, 12, .22f), Group(BloomType.Yellow, 11, .17f),
                    Group(BloomType.Pink, 6, .17f)),
                Wave(150, Group(BloomType.Lead, 6, .42f), Group(BloomType.Yellow, 12, .16f),
                    Boss(BossType.Scout, ScoutHealth))),
            new("광산의 경고",
                "광산 기술자 볼트가 철갑 침식체을 발견했습니다. 화살에 강한 적을 포격으로 막고 보급 수레를 지켜 주세요.",
                "폭약과 식량을 확보했습니다. 기술자들은 광산 깊은 곳에서 철의 파수꾼이 깨어났다고 전했습니다.",
                30, 270,
                Wave(95, Group(BloomType.Blue, 8, .65f), Group(BloomType.Lead, 2, 1.2f)),
                Wave(105, Group(BloomType.Lead, 5, 1f), Group(BloomType.Green, 6, .52f)),
                Wave(115, Group(BloomType.Yellow, 7, .5f), Group(BloomType.Lead, 5, .8f)),
                Wave(130, Group(BloomType.Lead, 7, .72f), Group(BloomType.Ceramic, 3, .95f))),
            new("철의 파수꾼",
                "아이어노스가 광산 입구를 넘어옵니다. 보스가 코어에 닿으면 방어선이 무너지므로, 화력을 모아 먼저 쓰러뜨리세요.",
                "아이어노스의 흉갑에서 별의 파편을 회수했습니다. 파편은 북쪽 회랑에서 불어오는 폭풍에 반응합니다.",
                32, 280,
                Wave(105, Group(BloomType.Green, 9, .54f), Group(BloomType.Lead, 4, .8f)),
                Wave(120, Group(BloomType.Ceramic, 4, .92f), Group(BloomType.Blue, 10, .52f)),
                Wave(130, Group(BloomType.Lead, 8, .64f), Group(BloomType.Yellow, 8, .44f)),
                Wave(150, Group(BloomType.Lead, 4, .8f), Boss(BossType.Ironos, 52))),
            new("안개 속 신호",
                "정찰병 실비아가 굽은 회랑에서 구조 신호를 보냈습니다. 은신한 적을 감지하는 마법사 타워를 배치해 정찰대를 구하세요.",
                "실비아가 돌아왔습니다. 회랑의 돌풍은 자연현상이 아니며, 폭풍 한가운데에서 누군가 길을 지우고 있습니다.",
                32, 310,
                Wave(95, Group(BloomType.Blue, 8, .62f, true)),
                Wave(105, Group(BloomType.Green, 7, .51f, true), Group(BloomType.Lead, 4, .8f)),
                Wave(115, Group(BloomType.Yellow, 9, .43f), Group(BloomType.Blue, 9, .48f, true)),
                Wave(125, Group(BloomType.Ceramic, 4, .86f), Group(BloomType.Green, 8, .46f, true)),
                Wave(140, Group(BloomType.Pink, 10, .37f), Group(BloomType.Ceramic, 5, .74f, true))),
            new("두 번째 바람",
                "피난대가 회랑을 건너는 동안 빠른 무리가 몰려옵니다. 빙결로 발을 묶고 굽은 길 곳곳에 화력을 나누세요.",
                "피난대가 협곡을 건넜습니다. 볼텍스가 신호탑에서 돌풍을 일으킨다는 사실이 밝혀졌습니다.",
                34, 300,
                Wave(105, Group(BloomType.Yellow, 12, .37f)),
                Wave(115, Group(BloomType.Pink, 10, .36f), Group(BloomType.Lead, 6, .68f)),
                Wave(125, Group(BloomType.Pink, 10, .32f, true), Group(BloomType.Ceramic, 4, .85f)),
                Wave(135, Group(BloomType.Ceramic, 6, .65f), Group(BloomType.Green, 12, .37f, true)),
                Wave(145, Group(BloomType.Yellow, 14, .30f), Group(BloomType.Ceramic, 7, .62f))),
            new("폭풍의 눈",
                "볼텍스는 가까운 타워의 공격을 늦추고 순간적으로 가속합니다. 입구와 출구 양쪽에 방어를 준비하세요.",
                "바람이 잦아들자 하늘 아래 숨겨진 별빛 성소가 모습을 드러냈습니다. 성소 안에서 코어의 맥박이 들립니다.",
                34, 330,
                Wave(110, Group(BloomType.Lead, 8, .62f), Group(BloomType.Pink, 9, .37f)),
                Wave(120, Group(BloomType.Green, 13, .36f, true), Group(BloomType.Ceramic, 5, .7f)),
                Wave(130, Group(BloomType.Ceramic, 8, .59f), Group(BloomType.Pink, 10, .33f)),
                Wave(140, Group(BloomType.Pink, 11, .34f, true), Group(BloomType.Lead, 9, .52f)),
                Wave(160, Group(BloomType.Ceramic, 4, .7f), Boss(BossType.Vortex, 76))),
            new("닫힌 성소",
                "아르카나가 성소 문을 해독하는 동안 분열하는 침식체을 막아야 합니다. 포격과 빙결을 함께 준비하세요.",
                "문이 열렸습니다. 아르카나는 봉인 장치가 코어의 힘을 훔쳐 글라키에스에게 보내고 있음을 알아냈습니다.",
                36, 340,
                Wave(110, Group(BloomType.Ceramic, 6, .72f)),
                Wave(120, Group(BloomType.Ceramic, 5, .65f, true), Group(BloomType.Lead, 7, .62f)),
                Wave(130, Group(BloomType.Pink, 15, .29f), Group(BloomType.Ceramic, 6, .64f)),
                Wave(140, Group(BloomType.Yellow, 16, .32f, true), Group(BloomType.Lead, 9, .52f)),
                Wave(150, Group(BloomType.Ceramic, 9, .53f), Group(BloomType.Pink, 12, .30f)),
                Wave(165, Group(BloomType.Ceramic, 6, .57f, true), Group(BloomType.Ceramic, 9, .51f))),
            new("별빛의 봉인",
                "세 개의 봉인이 흔들리고 있습니다. 철갑을 두른 적과 은신한 적이 번갈아 나오니 한 종류의 타워에 의존하지 마세요.",
                "봉인을 되찾았지만 마지막 문 너머가 얼어붙었습니다. 글라키에스가 훔친 별빛을 품은 채 코어로 향합니다.",
                38, 350,
                Wave(115, Group(BloomType.Lead, 10, .50f), Group(BloomType.Green, 11, .36f, true)),
                Wave(125, Group(BloomType.Ceramic, 9, .52f), Group(BloomType.Pink, 11, .29f)),
                Wave(135, Group(BloomType.Pink, 15, .28f, true), Group(BloomType.Lead, 8, .57f)),
                Wave(145, Group(BloomType.Ceramic, 7, .53f, true), Group(BloomType.Yellow, 15, .31f)),
                Wave(155, Group(BloomType.Lead, 11, .48f), Group(BloomType.Ceramic, 10, .48f)),
                Wave(170, Group(BloomType.Pink, 14, .27f, true), Group(BloomType.Ceramic, 12, .45f))),
            new("마지막 새벽",
                "글라키에스는 체력이 줄면 가까운 타워를 얼리고, 시간이 지나면 분열체를 부릅니다. 방어 타워를 여러 곳에 나눠 배치하세요.",
                "글라키에스가 쓰러지고 빼앗긴 별빛이 돌아왔습니다. 레오나와 수호대는 피난민과 함께 새벽의 봉화를 다시 올립니다.",
                40, 360,
                Wave(120, Group(BloomType.Ceramic, 8, .56f), Group(BloomType.Yellow, 12, .34f, true)),
                Wave(130, Group(BloomType.Lead, 11, .47f), Group(BloomType.Pink, 12, .29f)),
                Wave(140, Group(BloomType.Ceramic, 8, .5f, true), Group(BloomType.Ceramic, 6, .56f)),
                Wave(150, Group(BloomType.Pink, 16, .27f, true), Group(BloomType.Lead, 10, .49f)),
                Wave(160, Group(BloomType.Ceramic, 12, .42f), Group(BloomType.Pink, 15, .28f)),
                Wave(190, Group(BloomType.Ceramic, 6, .55f, true), Boss(BossType.Glacies, 115)))
        };

        public static readonly CampaignStage[] Stages = BuildStages();

        private static CampaignStage[] BuildStages()
        {
            var stages = new CampaignStage[Chapters.Length * StagesPerChapter];
            System.Array.Copy(Prologue, stages, Prologue.Length);
            for (int index = Prologue.Length; index < stages.Length; index++)
            {
                int region = index / StagesPerChapter;
                int mission = index % StagesPerChapter;
                int lives = 32 + region * 3;
                int waveCount = 4 + (region + mission) % 4;
                bool bossStage = mission == StagesPerChapter - 1;
                BossType bossType = region == 4 ? BossType.Ignis : (BossType)(1 + region % 3);
                bool holdCore = !bossStage && mission % 3 == 1;
                var waves = new WaveDefinition[waveCount];
                for (int wave = 0; wave < waveCount; wave++)
                {
                    int count = 6 + region + (mission + wave * 2) % 8;
                    float spacing = Mathf.Max(.27f, .69f - region * .025f - wave * .038f);
                    BloomType front = (BloomType)(1 + (mission * 3 + region + wave) % 7);
                    BloomType flanks = (BloomType)(1 + (mission + region * 2 + wave * 2) % 7);
                    var first = Group(front, count, spacing, region >= 2 && wave % 2 == 1);
                    var second = Group(flanks, 3 + region / 2 + wave, spacing + .13f, region >= 4 && mission % 2 == 0);
                    int reward = 105 + region * 7 + wave * 8;
                    waves[wave] = bossStage && wave == waveCount - 1
                        ? Wave(reward, first, Boss(bossType, 95 + region * 14))
                        : Wave(reward, first, second);
                }

                string name = $"{Chapters[region]} · {Locations[mission]}";
                string briefing = bossStage ? $"보스 격파 · {BossBloomBehaviour.DisplayName(bossType)}의 코어 접근을 막으세요."
                    : holdCore ? "코어 체력을 목표치 이상으로 유지하면 다음 스테이지가 열립니다."
                    : "침식체가 새 경로로 접근합니다. 굽은 길을 두루 공격할 수 있는 곳에 타워를 배치하세요.";
                string debrief = index == stages.Length - 1 ? "황혼의 성채를 탈환했습니다. 백 번째 전투의 별빛이 모든 전장을 밝힙니다."
                    : bossStage ? "파수꾼을 격파했습니다. 다음 지역으로 향하는 길이 열렸습니다."
                    : "방어 임무를 완료했습니다. 다음 스테이지가 열렸습니다.";
                stages[index] = new CampaignStage(name, briefing, debrief, lives, 310 + region * 19, waves)
                {
                    MinimumCore = holdCore ? Mathf.CeilToInt(lives * .55f) : 1
                };
            }
            return stages;
        }

        public static int Stars(int stage) => Mathf.Clamp(PlayerPrefs.GetInt(SaveKey(stage), 0), 0, 3);

        public static int LastUnlocked
        {
            get
            {
                int stage = 0;
                while (stage < Stages.Length - 1 && Stars(stage) > 0) stage++;
                return stage;
            }
        }

        public static int EarnedStars(int stage, int remainingLives)
        {
            int startingLives = Stages[stage].Lives;
            if (remainingLives <= 0) return 0;
            if (remainingLives >= startingLives) return 3;
            return remainingLives * 2 >= startingLives ? 2 : 1;
        }

        public static void SaveClear(int stage, int remainingLives)
        {
            int stars = EarnedStars(stage, remainingLives);
            if (stars <= Stars(stage)) return;
            PlayerPrefs.SetInt(SaveKey(stage), stars);
            PlayerPrefs.Save();
        }

        private static string SaveKey(int stage) => $"AG_Campaign_Stage_{stage + 1}_Stars";

        private static WaveDefinition Wave(int gold, params WaveSpawnGroup[] groups) =>
            new() { clearBonusGold = gold, groups = new List<WaveSpawnGroup>(groups) };

        private static WaveSpawnGroup Group(BloomType type, int count, float interval, bool camo = false) =>
            new() { bloomType = type, count = count, spawnInterval = interval, isCamo = camo };

        private static WaveSpawnGroup Boss(BossType type, int hp) => new()
        {
            bloomType = BloomType.Moab,
            count = 1,
            startDelay = 1f,
            bossType = type,
            bossHp = type == BossType.Scout ? hp : Mathf.CeilToInt(hp * 1.2f),
            bossBreachFailsStage = true
        };
    }
}
