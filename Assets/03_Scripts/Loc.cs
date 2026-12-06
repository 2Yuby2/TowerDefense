using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language { Korean, English }

// 언어 설정과 번역. 코드에는 한국어 문장을 그대로 쓰고, 화면에 띄울 때 Loc.T("문장")로 감싼다.
// 영어로 설정되어 있으면 아래 표에서 영어 문장을 찾아 돌려준다 (표에 없으면 한국어 그대로).
// 새 문장을 추가했으면 English 표에 한 줄 넣어 주면 된다.
public static class Loc
{
    const string PrefKey = "settings.language";

    public static event Action Changed;   // 언어가 바뀌면 불린다 (화면 글자를 다시 쓰기 위해)

    public static Language Current
    {
        get
        {
            int saved = PlayerPrefs.GetInt(PrefKey, -1);
            if (saved >= 0) return (Language)saved;
            // 처음 켰을 때는 컴퓨터 언어를 따른다
            return Application.systemLanguage == SystemLanguage.Korean ? Language.Korean : Language.English;
        }
        set
        {
            if (Current == value && PlayerPrefs.HasKey(PrefKey)) return;
            PlayerPrefs.SetInt(PrefKey, (int)value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    // 번역
    public static string T(string korean)
    {
        if (string.IsNullOrEmpty(korean) || Current == Language.Korean) return korean;
        return English.TryGetValue(korean, out string en) ? en : korean;
    }

    // 번역 + 빈칸 채우기. 예: Loc.F("웨이브 {0} 시작!", 3)
    public static string F(string korean, params object[] args)
    {
        return string.Format(T(korean), args);
    }

    static readonly Dictionary<string, string> English = new Dictionary<string, string>
    {
        // ── 타이틀 ──
        { "랜덤 타워 디펜스", "Random Tower Defense" },
        { "뽑고, 합치고, 막아내라!", "Summon, merge, defend!" },
        { "게임 시작", "Start Game" },
        { "게임 종료", "Quit" },
        { "무한 모드", "Endless Mode" },
        { "스테이지 선택", "Select Stage" },
        { "뒤로", "Back" },
        { "잠김", "Locked" },
        { "클리어", "Cleared" },
        { "도전!", "Play!" },
        { "최고 웨이브 {0}", "Best wave {0}" },
        { "웨이브 {0}에서 무너졌어요 (최고 기록 {1})", "Fell on wave {0} (best {1})" },

        // ── 설정 ──
        { "설정", "Settings" },
        { "효과음", "Sound FX" },
        { "배경음", "Music" },
        { "켬", "On" },
        { "끔", "Off" },
        { "언어", "Language" },
        { "닫기", "Close" },

        // ── 게임 화면 ──
        { "나가기", "Exit" },
        { "골드", "Gold" },
        { "목숨", "Lives" },
        { "적", "Enemies" },
        { "웨이브", "Wave" },
        { "바로 시작 ({0}초 후 자동)", "Start now (auto in {0}s)" },
        { "웨이브 진행 중...", "Wave in progress..." },
        { "배속 x{0}", "Speed x{0}" },
        { "유닛 뽑기", "Summon" },
        { "유닛 뽑기 ({0}G)", "Summon ({0}G)" },
        { "뽑기 창 닫기", "Close" },
        { "등급 강화", "Upgrade" },
        { "강화 창 닫기", "Close" },
        { "판매", "Sell" },
        { "판매 (+{0}G)", "Sell (+{0}G)" },
        { "(강화 +{0}%)", "(Upgrade +{0}%)" },
        { "공격력 {0}{1}   공속 {2}/초   사거리 {3}", "ATK {0}{1}   Rate {2}/s   Range {3}" },
        { "합성 전용", "Merge only" },
        { "뽑기 ({0}G)", "Summon ({0}G)" },
        { "방금 뽑은 유닛: {0}", "Last summoned: {0}" },
        { "아직 뽑은 유닛이 없어요", "No units summoned yet" },
        { "강화하면 그 등급 유닛 전체의 공격력이 올라가요", "Upgrading raises the attack of every unit of that grade" },
        { "공격력 +{0}%", "ATK +{0}%" },
        { "최대", "MAX" },
        { "강화 ({0}G)", "Upgrade ({0}G)" },
        { "{0} 등장!", "{0} appeared!" },
        { "모든 스테이지 클리어!", "All Stages Cleared!" },
        { "패배...", "Defeat..." },
        { "남은 목숨 {0}", "Lives left: {0}" },
        { "웨이브 {0}에서 무너졌어요", "Fell on wave {0}" },
        { "타이틀로", "Title" },
        { "다시 하기", "Retry" },
        { "스테이지 클리어!", "Stage Clear!" },
        { "다음 스테이지로 이동합니다...", "Moving to the next stage..." },

        // ── 알림 메시지 ──
        { "골드가 부족해요", "Not enough gold" },
        { "빈 자리가 없어요", "No empty spots" },
        { "[{0}] {1} 등장!", "[{0}] {1} appeared!" },
        { "최고 등급은 합성할 수 없어요", "Top grade units can't be merged" },
        { "{0} 등급에 유닛이 없어요", "No units in {0} grade" },
        { "합성 성공! [{0}] {1}", "Merged! [{0}] {1}" },
        { "{0} 판매 (+{1}G)", "Sold {0} (+{1}G)" },
        { "{0} 등급은 이미 최대 강화예요", "{0} is already fully upgraded" },
        { "{0} 등급 강화 Lv {1} (공격력 +{2}%)", "{0} upgraded to Lv {1} (ATK +{2}%)" },
        { "웨이브 {0} - 보스 등장!", "Wave {0} - Boss incoming!" },
        { "웨이브 {0} 시작!", "Wave {0} start!" },

        // ── 공격 방식 ──
        { "범위 공격 (반경 {0})", "Splash (radius {0})" },
        { "둔화 {0}% ({1}초)", "Slow {0}% ({1}s)" },
        { "연쇄 번개 ({0}회 튐)", "Chain lightning ({0} jumps)" },
        { "단일 공격", "Single target" },

        // ── 등급 ──
        { "일반", "Common" },
        { "레어", "Rare" },
        { "유니크", "Unique" },
        { "레전드", "Legend" },
        { "신화", "Mythic" },

        // ── 유닛 ──
        { "기본 타워", "Basic Tower" },
        { "연사 타워", "Rapid Tower" },
        { "냉기 타워", "Frost Tower" },
        { "저격 타워", "Sniper Tower" },
        { "대포 타워", "Cannon Tower" },
        { "번개 타워", "Lightning Tower" },
        { "강철 저격수", "Steel Sniper" },
        { "화염 박격포", "Flame Mortar" },
        { "서리 마법사", "Frost Mage" },
        { "폭풍 타워", "Storm Tower" },
        { "용암 대포", "Lava Cannon" },
        { "천둥의 신", "Thunder God" },
        { "종말의 포", "Doom Cannon" },

        // ── 스테이지 ──
        { "스테이지 1", "Stage 1" },
        { "스테이지 2", "Stage 2" },
        { "스테이지 {0}/{1}", "Stage {0}/{1}" },
        { "초원", "Meadow" },
        { "지그재그 협곡", "Zigzag Canyon" },
        { "갈림길", "Crossroads" },
        { "이끼 늪", "Mossy Swamp" },
        { "뱀 골짜기", "Serpent Valley" },
        { "바위 언덕", "Rocky Hills" },
        { "거미 동굴", "Spider Cave" },
        { "철의 길", "Iron Road" },
        { "수정 신전", "Crystal Temple" },
        { "보스: 바위 골렘", "Boss: Rock Golem" },

        // ── 적 / 보스 ──
        { "보스", "Boss" },
        { "바위 골렘", "Rock Golem" },
        { "보스를 막아내세요!", "Stop the boss!" },
        { "{0}이(가) 분노했어요!", "{0} is enraged!" },
        { "막힘", "Blocked" },
    };
}
