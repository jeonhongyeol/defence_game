using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstralGuardians.Localization
{
    public enum SupportedLanguage { Korean = 0, English = 1, Japanese = 2 }

    public class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance { get; private set; }
        public static event Action OnLanguageChanged;

        private const string PrefKey = "AG_SelectedLanguage";
        public SupportedLanguage CurrentLanguage { get; private set; } = SupportedLanguage.Korean;

        private readonly Dictionary<string, Dictionary<SupportedLanguage, string>> _table = new()
        {
            ["UI_TITLE"]             = new() { [SupportedLanguage.Korean] = "아스트랄 가디언즈", [SupportedLanguage.English] = "ASTRAL GUARDIANS", [SupportedLanguage.Japanese] = "アストラル・ガーディアンズ" },
            ["UI_BTN_PLAY"]          = new() { [SupportedLanguage.Korean] = "PLAY", [SupportedLanguage.English] = "PLAY", [SupportedLanguage.Japanese] = "プレイ" },
            ["UI_BTN_COOP"]          = new() { [SupportedLanguage.Korean] = "협동 모드", [SupportedLanguage.English] = "CO-OP", [SupportedLanguage.Japanese] = "協力プレイ" },
            ["UI_MENU_HEROES"]       = new() { [SupportedLanguage.Korean] = "HEROES", [SupportedLanguage.English] = "HEROES", [SupportedLanguage.Japanese] = "ヒーロー" },
            ["UI_MENU_TOWERS"]       = new() { [SupportedLanguage.Korean] = "TOWERS", [SupportedLanguage.English] = "TOWERS", [SupportedLanguage.Japanese] = "タワー" },
            ["UI_MENU_SHOP"]         = new() { [SupportedLanguage.Korean] = "SHOP", [SupportedLanguage.English] = "SHOP", [SupportedLanguage.Japanese] = "ショップ" },
            ["UI_HUD_WAVE"]          = new() { [SupportedLanguage.Korean] = "웨이브 {0}/{1}", [SupportedLanguage.English] = "Wave {0}/{1}", [SupportedLanguage.Japanese] = "ウェーブ {0}/{1}" },
            ["UI_BTN_UPGRADE"]       = new() { [SupportedLanguage.Korean] = "업그레이드", [SupportedLanguage.English] = "UPGRADE", [SupportedLanguage.Japanese] = "アップグレード" },
            ["UI_BTN_SELL"]          = new() { [SupportedLanguage.Korean] = "판매", [SupportedLanguage.English] = "SELL", [SupportedLanguage.Japanese] = "売却" },
            ["UI_LOCKED_PATH"]       = new() { [SupportedLanguage.Korean] = "경로 잠김", [SupportedLanguage.English] = "LOCKED", [SupportedLanguage.Japanese] = "ロック中" },
            ["UI_TARGET_FIRST"]      = new() { [SupportedLanguage.Korean] = "첫 번째", [SupportedLanguage.English] = "FIRST", [SupportedLanguage.Japanese] = "先頭" },
            ["UI_TARGET_LAST"]       = new() { [SupportedLanguage.Korean] = "마지막", [SupportedLanguage.English] = "LAST", [SupportedLanguage.Japanese] = "最後尾" },
            ["UI_TARGET_STRONG"]     = new() { [SupportedLanguage.Korean] = "강한 적", [SupportedLanguage.English] = "STRONG", [SupportedLanguage.Japanese] = "強敵" },
            ["UI_TARGET_CLOSE"]      = new() { [SupportedLanguage.Korean] = "가까운 적", [SupportedLanguage.English] = "CLOSE", [SupportedLanguage.Japanese] = "近距離" },
            ["HERO_LEONA_NAME"]      = new() { [SupportedLanguage.Korean] = "레오나", [SupportedLanguage.English] = "LEONA", [SupportedLanguage.Japanese] = "レオナ" },
            ["HERO_SILVIA_NAME"]     = new() { [SupportedLanguage.Korean] = "실비아", [SupportedLanguage.English] = "SILVIA", [SupportedLanguage.Japanese] = "シルビア" },
            ["HERO_VOLT_NAME"]       = new() { [SupportedLanguage.Korean] = "볼트", [SupportedLanguage.English] = "VOLT", [SupportedLanguage.Japanese] = "ボルト" },
            ["HERO_ARCANA_NAME"]     = new() { [SupportedLanguage.Korean] = "아르카나", [SupportedLanguage.English] = "ARCANA", [SupportedLanguage.Japanese] = "アルカナ" },
            ["TOWER_ARCHER_NAME"]    = new() { [SupportedLanguage.Korean] = "견습 궁수", [SupportedLanguage.English] = "Apprentice Archer", [SupportedLanguage.Japanese] = "見習い弓兵" },
            ["TOWER_BOOMERANG_NAME"] = new() { [SupportedLanguage.Korean] = "부메랑 투척수", [SupportedLanguage.English] = "Boomerang Thrower", [SupportedLanguage.Japanese] = "ブーメラン投げ手" },
            ["TOWER_CANNON_NAME"]    = new() { [SupportedLanguage.Korean] = "대포 포수", [SupportedLanguage.English] = "Cannon Gunner", [SupportedLanguage.Japanese] = "大砲砲手" },
            ["TOWER_ICE_NAME"]       = new() { [SupportedLanguage.Korean] = "빙결 술사", [SupportedLanguage.English] = "Frost Mage", [SupportedLanguage.Japanese] = "氷結魔導士" },
            ["TOWER_WIZARD_NAME"]    = new() { [SupportedLanguage.Korean] = "비전 마법사", [SupportedLanguage.English] = "Arcane Wizard", [SupportedLanguage.Japanese] = "秘術の魔導士" }
        };

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // 한국어(0) 기본 디폴트
            int saved = PlayerPrefs.GetInt(PrefKey, (int)SupportedLanguage.Korean);
            CurrentLanguage = Enum.IsDefined(typeof(SupportedLanguage), saved)
                ? (SupportedLanguage)saved
                : SupportedLanguage.Korean;
        }

        public void SetLanguage(SupportedLanguage lang)
        {
            if (CurrentLanguage == lang) return;
            CurrentLanguage = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke();
        }

        public void SetLanguageByIndex(int languageIndex)
        {
            if (Enum.IsDefined(typeof(SupportedLanguage), languageIndex))
                SetLanguage((SupportedLanguage)languageIndex);
        }

        public string GetText(string key, params object[] args)
        {
            if (!_table.TryGetValue(key, out var langMap)) return key;
            if (!langMap.TryGetValue(CurrentLanguage, out string template))
                template = langMap[SupportedLanguage.Korean];
            return (args != null && args.Length > 0) ? string.Format(template, args) : template;
        }
    }
}
