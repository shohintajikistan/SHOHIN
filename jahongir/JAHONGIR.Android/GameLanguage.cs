using System;
using System.Collections.Generic;
using System.IO;

namespace JAHONGIR;

internal static class GameLanguage
{
    internal sealed record Language(string Code, string NativeName);
    internal static readonly Language[] Languages =
    {
        new("ru", "Русский"), new("tg", "Тоҷикӣ"), new("en", "English"),
        new("uz", "O‘zbekcha"), new("tr", "Türkçe"), new("fa", "فارسی"),
        new("ar", "العربية"), new("zh", "中文"), new("fr", "Français"), new("de", "Deutsch")
    };
    internal static string Current { get; private set; } = "ru";

    private static readonly Dictionary<string, string[]> Text = new()
    {
        ["settings"] = new[] { "НАСТРОЙКИ", "ТАНЗИМОТ", "SETTINGS", "SOZLAMALAR", "AYARLAR", "تنظیمات", "الإعدادات", "设置", "PARAMÈTRES", "EINSTELLUNGEN" },
        ["language"] = new[] { "ЯЗЫК ИГРЫ", "ЗАБОНИ БОЗӢ", "GAME LANGUAGE", "O‘YIN TILI", "OYUN DİLİ", "زبان بازی", "لغة اللعبة", "游戏语言", "LANGUE DU JEU", "SPIELSPRACHE" },
        ["level"] = new[] { "УРОВЕНЬ", "САТҲ", "LEVEL", "DARAJA", "SEVİYE", "مرحله", "المستوى", "关卡", "NIVEAU", "LEVEL" },
        ["gold"] = new[] { "ЗОЛОТО", "ТИЛЛО", "GOLD", "OLTIN", "ALTIN", "طلا", "الذهب", "金币", "OR", "GOLD" },
        ["bases"] = new[] { "БАЗЫ", "ПОЙГОҲҲО", "BASES", "BAZALAR", "ÜSLER", "پایگاه‌ها", "القواعد", "基地", "BASES", "BASEN" },
        ["attack_hint"] = new[] { "ВЫБЕРИ БАЗУ, ЗАТЕМ ЦЕЛЬ ДЛЯ АТАКИ", "ПОЙГОҲРО ИНТИХОБ КУН, БАЪД ҲАДАФРО", "SELECT A BASE, THEN TAP A TARGET TO ATTACK", "BAZANI, SO‘NG HUJUM NISHONINI TANLANG", "ÜSSÜ SEÇ, SONRA SALDIRI HEDEFİNE DOKUN", "پایگاه و سپس هدف حمله را انتخاب کنید", "اختر قاعدة ثم اضغط هدف الهجوم", "选择基地，再点击目标进攻", "CHOISISSEZ UNE BASE PUIS UNE CIBLE", "BASIS UND DANACH ANGRIFFSZIEL WÄHLEN" },
        ["transfer"] = new[] { "ПЕРЕБРОСКА", "ГУЗАРОНИДАН", "TRANSFER", "KO‘CHIRISH", "NAKİL", "انتقال", "نقل القوات", "调兵", "TRANSFERT", "VERLEGEN" },
        ["upgrade_cost"] = new[] { "УЛУЧШЕНИЕ: ЦЕНА", "БЕҲБУД: НАРХ", "UPGRADE COST", "YANGILASH NARXI", "GELİŞTİRME MALİYETİ", "هزینه ارتقا", "تكلفة التطوير", "升级费用", "COÛT AMÉLIORATION", "UPGRADE-KOSTEN" },
        ["campaign"] = new[] { "КАМПАНИЯ", "МАЪРАКА", "CAMPAIGN", "KAMPANIYA", "SEFER", "کارزار", "الحملة", "战役", "CAMPAGNE", "KAMPAGNE" },
        ["defeat"] = new[] { "ПОРАЖЕНИЕ", "ШИКАСТ", "DEFEAT", "MAG‘LUBIYAT", "YENİLGİ", "شکست", "هزيمة", "失败", "DÉFAITE", "NIEDERLAGE" },
        ["restart"] = new[] { "НАЖМИ BACK ДЛЯ РЕСТАРТА", "БАРОИ АЗ НАВ ОҒОЗ КАРДАН BACK", "PRESS BACK TO RESTART", "QAYTA BOSHLASH UCHUN BACK", "YENİDEN BAŞLATMAK İÇİN BACK", "برای شروع دوباره BACK را بزنید", "اضغط BACK لإعادة التشغيل", "按返回键重新开始", "APPUYEZ SUR BACK POUR RECOMMENCER", "BACK ZUM NEUSTART DRÜCKEN" }
    };

    internal static string Get(string key)
    {
        if (!Text.TryGetValue(key, out var values)) return key;
        int index = Array.FindIndex(Languages, x => x.Code == Current);
        return values[Math.Max(0, index)];
    }

    internal static void Set(string code)
    {
        if (Array.Exists(Languages, x => x.Code == code)) Current = code;
        Save();
    }

    internal static void Load()
    {
        try
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "jahongir-language.txt");
            if (File.Exists(path))
            {
                string saved = File.ReadAllText(path).Trim();
                if (Array.Exists(Languages, x => x.Code == saved)) Current = saved;
            }
        }
        catch { Current = "ru"; }
    }

    private static void Save()
    {
        try
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "jahongir-language.txt"), Current);
        }
        catch { }
    }
}
