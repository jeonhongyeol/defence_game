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
        public const int StagesPerChapter = 3;
        public static readonly string[] Chapters = { "새벽의 전초선", "폭풍의 회랑", "별빛의 심장" };

        public static readonly CampaignStage[] Stages =
        {
            new("꺼져 가는 봉화",
                "레오나가 쓰러진 전령에게서 마지막 봉화의 위치를 알아냈습니다. 코어를 지켜 피난 행렬에 길을 밝혀 주세요.",
                "봉화가 켜졌습니다. 피난민은 살아남았고, 전령의 지도에서 광산으로 이어지는 보급로가 드러났습니다.",
                28, 230,
                Wave(90, Group(BloomType.Red, 7, .85f)),
                Wave(100, Group(BloomType.Red, 8, .65f), Group(BloomType.Blue, 4, .75f)),
                Wave(110, Group(BloomType.Blue, 9, .58f), Group(BloomType.Green, 4, .75f)),
                Wave(120, Group(BloomType.Green, 8, .55f), Group(BloomType.Yellow, 5, .68f))),
            new("광산의 경고",
                "광산 기술자 볼트가 철갑 블룸을 발견했습니다. 화살에 강한 적을 포격으로 막고 보급 수레를 지켜 주세요.",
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
                "정찰병 실비아가 굽은 회랑에서 구조 신호를 보냈습니다. 은신 적을 노리는 마법사를 세워 정찰대를 구하세요.",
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
                "아르카나가 성소 문을 해독하는 동안 분열하는 블룸을 막아야 합니다. 포격과 빙결을 함께 준비하세요.",
                "문이 열렸습니다. 아르카나는 봉인 장치가 코어의 힘을 훔쳐 글라키에스에게 보내고 있음을 알아냈습니다.",
                36, 340,
                Wave(110, Group(BloomType.Ceramic, 6, .72f)),
                Wave(120, Group(BloomType.Ceramic, 5, .65f, true), Group(BloomType.Lead, 7, .62f)),
                Wave(130, Group(BloomType.Pink, 15, .29f), Group(BloomType.Ceramic, 6, .64f)),
                Wave(140, Group(BloomType.Yellow, 16, .32f, true), Group(BloomType.Lead, 9, .52f)),
                Wave(150, Group(BloomType.Ceramic, 9, .53f), Group(BloomType.Pink, 12, .30f)),
                Wave(165, Group(BloomType.Ceramic, 6, .57f, true), Group(BloomType.Ceramic, 9, .51f))),
            new("별빛의 봉인",
                "세 개의 봉인이 흔들리고 있습니다. 철갑과 은신 적이 번갈아 오니 한 종류의 타워에 의존하지 마세요.",
                "봉인을 되찾았지만 마지막 문 너머가 얼어붙었습니다. 글라키에스가 훔친 별빛을 품은 채 코어로 향합니다.",
                38, 350,
                Wave(115, Group(BloomType.Lead, 10, .50f), Group(BloomType.Green, 11, .36f, true)),
                Wave(125, Group(BloomType.Ceramic, 9, .52f), Group(BloomType.Pink, 11, .29f)),
                Wave(135, Group(BloomType.Pink, 15, .28f, true), Group(BloomType.Lead, 8, .57f)),
                Wave(145, Group(BloomType.Ceramic, 7, .53f, true), Group(BloomType.Yellow, 15, .31f)),
                Wave(155, Group(BloomType.Lead, 11, .48f), Group(BloomType.Ceramic, 10, .48f)),
                Wave(170, Group(BloomType.Pink, 14, .27f, true), Group(BloomType.Ceramic, 12, .45f))),
            new("마지막 새벽",
                "글라키에스는 체력이 줄면 가까운 타워를 얼리고, 시간이 지나면 분열체를 부릅니다. 방어를 여러 위치에 나누세요.",
                "글라키에스가 쓰러지고 빼앗긴 별빛이 돌아왔습니다. 레오나와 수호대는 피난민과 함께 새벽의 봉화를 다시 올립니다.",
                40, 360,
                Wave(120, Group(BloomType.Ceramic, 8, .56f), Group(BloomType.Yellow, 12, .34f, true)),
                Wave(130, Group(BloomType.Lead, 11, .47f), Group(BloomType.Pink, 12, .29f)),
                Wave(140, Group(BloomType.Ceramic, 8, .5f, true), Group(BloomType.Ceramic, 6, .56f)),
                Wave(150, Group(BloomType.Pink, 16, .27f, true), Group(BloomType.Lead, 10, .49f)),
                Wave(160, Group(BloomType.Ceramic, 12, .42f), Group(BloomType.Pink, 15, .28f)),
                Wave(190, Group(BloomType.Ceramic, 6, .55f, true), Boss(BossType.Glacies, 115)))
        };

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
            bossHp = hp,
            bossBreachFailsStage = true
        };
    }
}
