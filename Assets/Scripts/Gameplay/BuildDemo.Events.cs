using UnityEngine;

namespace AstralGuardians.Gameplay
{
    public sealed partial class BuildDemo
    {
        private void DrawDailyRewards(BattleLayout hud)
        {
            var frame = new Rect(hud.Width * .5f - 319f, hud.Height * .5f - 190f, 638f, 380f);
            WorldFrame(frame);
            var title = new Rect(frame.center.x - 169f, frame.y + 4f, 338f, 49f);
            TitlePlaque(title, "7일 출석 보상");
            if (WorldButton(new Rect(frame.xMax - 54f, frame.y + 11f, 39f, 36f), "X"))
            {
                _worldPanel = WorldPanel.None;
                return;
            }

            bool ready = _armory.CanClaimDaily;
            int claimed = _armory.DailyClaimedThisCycle;
            for (int day = 0; day < 7; day++)
            {
                bool grand = day == 6;
                bool earned = day < claimed;
                bool available = ready && day == claimed;
                Rect card = grand
                    ? new Rect(frame.x + 414f, frame.y + 63f, 198f, 251f)
                    : new Rect(frame.x + 23f + day % 3 * 128f, frame.y + 63f + day / 3 * 129f, 121f, 121f);
                Color tone = grand ? new Color(.72f, .48f, .15f) :
                    earned ? new Color(.25f, .39f, .25f) :
                    day % 3 == 1 ? new Color(.23f, .33f, .57f) : new Color(.48f, .32f, .18f);
                PaintedCard(card, tone, available || grand);
                if (grand)
                    Image(new Rect(card.x + 2f, card.y + 29f, card.width - 4f, 153f),
                        "Glow", new Color(1f, .65f, .17f, .69f), ScaleMode.StretchToFill);

                ArmoryProfile.DailyPrize reward = ArmoryProfile.PrizeFor(day);
                Label(new Rect(card.x, card.y + 5f, card.width, 24f),
                    grand ? "7일 차 특별 보상" : $"{day + 1}일 차", _center, Gold);
                Image(new Rect(card.x + 14f, card.y + 29f, card.width - 28f, grand ? 147f : 53f),
                    reward.Image, earned || available || grand ? Color.white : new Color(.74f, .76f, .82f));
                Label(new Rect(card.x, card.yMax - (grand ? 62f : 37f), card.width, 22f),
                    reward.Caption, _center, Cream);
                var status = new Rect(card.x + 6f, card.yMax - 24f, card.width - 12f, 18f);
                Fill(status, earned ? new Color(.13f, .30f, .12f, .94f) : Ink, 5f);
                Label(status, earned ? "수령 완료" : available ? "오늘의 보상" : "잠김", _center,
                    earned ? new Color(.62f, 1f, .58f) : available ? Gold : Rim);
            }

            if (WorldButton(new Rect(frame.center.x - 106f, frame.yMax - 56f, 212f, 47f),
                ready ? "보상 받기" : "내일 다시 받기", true, ready))
                _armory.ClaimDaily();
        }

        private void DrawBossWarning(BattleLayout hud)
        {
            BossType boss = _spawner.WarningBoss;
            float remaining = _spawner.WarningRemaining;
            float elapsed = WaveSpawner.BossWarningDuration - remaining;
            float pulse = .53f + Mathf.Sin(elapsed * 9f) * .17f;
            DimScreen(new Color(.33f, .045f, .021f, .33f * pulse));
            var silhouette = new Rect(hud.Width * .62f, hud.Height * .05f, hud.Width * .35f, hud.Height * .49f);
            Image(silhouette, BossBloomBehaviour.Artwork(boss), new Color(1f, .84f, .64f, .91f));
            float width = Mathf.Lerp(405f, 476f, Mathf.SmoothStep(0f, 1f, elapsed / .25f));
            var plate = new Rect(hud.Width * .5f - width * .5f, hud.Height * .5f - 89f, width, 178f);
            Image(Inset(plate, -39f), "Glow", new Color(1f, .24f, .036f, pulse), ScaleMode.StretchToFill);
            Image(plate, "BossWarning", Color.white, ScaleMode.StretchToFill);
            Label(new Rect(plate.x, plate.y + 32f, plate.width, 47f), "보스 출현", _title, Gold);
            Label(new Rect(plate.x, plate.y + 82f, plate.width, 33f), BossBloomBehaviour.DisplayName(boss), _center, Cream);
            var progress = new Rect(plate.center.x - 115f, plate.y + 127f, 230f, 6f);
            Fill(progress, Ink, 3f);
            progress.width *= Mathf.Clamp01(remaining / WaveSpawner.BossWarningDuration);
            Fill(progress, Gold, 3f);
            Label(new Rect(plate.x, plate.y + 137f, plate.width, 22f), "보스가 코어에 닿기 전에 격파하세요.", _center, Cream);
        }
    }
}
