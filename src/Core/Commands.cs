using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>a command of Yamato: what it is called (and called while it is on), the short word under its Quick Panel tile, its icon and search words.
/// External: another copy of the program / the Linux IPC socket may ask for it. Keep: the Command Palette stays open after it</summary>
sealed record CommandDef(string Id, string Ua, string En, string OnUa, string OnEn, string ShortUa, string ShortEn, string OnShortUa, string OnShortEn, string SubUa, string SubEn, string Icon, string OnIcon, string Keys, bool Keep, bool External);

/// <summary>One list of what Yamato can do. The Command Palette, the Quick Panel, the tray menu, the IPC allowlist and Desk.Command all read it,
/// so a command cannot exist in one place and be missing (or do something else) in another.</summary>
static class Commands
{
    static CommandDef D(string id, string ua, string en, string sua, string sen, string ico, string keys, bool keep = false, bool ext = true, string onUa = null, string onEn = null, string shUa = null, string shEn = null, string onShUa = null, string onShEn = null, string onIco = null)
        => new(id, ua, en, onUa ?? ua, onEn ?? en, shUa ?? ua, shEn ?? en, onShUa ?? shUa ?? onUa ?? ua, onShEn ?? shEn ?? onEn ?? en, sua, sen, ico, onIco ?? ico, keys, keep, ext);

    public static readonly CommandDef[] All =
    {
        D("edit", "Редагувати стіл", "Edit desktop", "Перетягування й розмір віджетів", "Move and resize widgets", Ico.Pen, "edit move resize layout редагувати перемістити розмір сітка",
            onUa: "Завершити редагування", onEn: "Finish editing", shUa: "Редагувати", shEn: "Edit", onShUa: "Готово", onShEn: "Done"),
        D("clean", "Сховати віджети", "Hide widgets", "Чистий стіл: розкладка лишається", "Clean desktop: the layout stays", Ico.Eye, "clean hide show widgets чистий сховати показати віджети", keep: true,
            onUa: "Показати віджети", onEn: "Show widgets", shUa: "Сховати", shEn: "Hide", onShUa: "Показати", onShEn: "Show"),
        D("next", "Наступні шпалери", "Next wallpaper", "Перемкнути на наступну живу сцену", "Switch to the next live scene", Ico.Next, "next wallpaper scene наступні шпалери сцена фон", keep: true,
            shUa: "Далі", shEn: "Next"),
        D("pausebg", "Пауза живого фону", "Pause live background", "Заощадити ресурси відеокарти", "Lower the GPU load of the wallpaper", Ico.Pause, "pause resume wallpaper gpu пауза фон відеокарта", keep: true,
            onUa: "Відновити живий фон", onEn: "Resume live background", shUa: "Пауза фону", shEn: "Pause", onShUa: "Старт фону", onShEn: "Resume", onIco: Ico.Play),
        D("autohold", "Утримати поточний стіл", "Hold the current desktop", "Автоперемикання за грою чи програмою стане на паузу", "Switching by game or program pauses", Ico.User, "auto hold profile set утримати набір профіль автоперемикання", keep: true, ext: false,
            onUa: "Увімкнути автоперемикання", onEn: "Resume auto switching"),
        D("code", "Стиль «Код»", "Code style", "Віджети як у терміналі", "Widgets like a terminal", Ico.Code, "code style terminal mono hacker код стиль термінал моноширинний хакер", keep: true, ext: false,
            onUa: "Звичайний стиль", onEn: "Usual style"),
        D("glass", "Стиль «Скло»", "Glass style", "Прозорі віджети, як на iPhone", "Clear widgets, like on an iPhone", Ico.Drop, "glass liquid iphone ios transparent style скло скляний прозорий айфон стиль", keep: true, ext: false,
            onUa: "Звичайний стиль", onEn: "Usual style"),
        D("quickpanel", "Центр керування", "Control Center", "Набори, медіа, звук і швидкі дії", "Sets, media, sound and quick actions", Ico.Sliders, "quick panel control center швидкі центр керування", keep: true),
        D("palette", "Пошук", "Search", "Програми, проєкти, файли, відкриті вікна й калькулятор", "Apps, projects, files, open windows and a calculator", Ico.Search, "palette search command палітра пошук"),
        D("aichat", "Чат із ШІ", "AI chat", "Маленьке вікно з першим ШІ зі списку", "A small window with the first AI of the list", Ico.Chat, "ai chat chatgpt claude gemini ші чат бот"),
        D("panel", "Налаштування", "Settings", "Усі параметри Yamato", "All Yamato settings", Ico.Gear, "settings config options налаштування параметри"),
        D("auto", "Запускати разом із системою", "Start with the system", "Автозапуск після входу", "Start after sign-in", Ico.Bolt, "autostart startup boot автозапуск старт", keep: true, ext: false),
        D("quit", "Вимкнути Yamato", "Quit Yamato", "Завершити роботу програми", "Exit Yamato Desktop", Ico.Close, "quit exit close вихід закрити вимкнути"),
    };

    /// <summary>the four tiles of the Quick Panel and the quick actions of an empty Command Palette</summary>
    public static readonly string[] QuickPanel = { "edit", "clean", "next", "pausebg" };
    public static readonly string[] PaletteQuick = { "edit", "clean", "next", "quickpanel" };
    /// <summary>the tray menu (Windows); "-" is a separator</summary>
    public static readonly string[] Tray = { "quickpanel", "palette", "aichat", "-", "panel", "next", "edit", "clean", "auto", "-", "quit" };
    /// <summary>asked by the program itself, not offered anywhere (a full-screen program came or left, a click on the notice of a new version)</summary>
    static readonly string[] Internal = { "full", "ctrl", "news" };

    public static CommandDef Get(string id) => Array.Find(All, d => d.Id == id);
    public static bool Known(string id) => Get(id) != null || Array.IndexOf(Internal, id) >= 0;
    /// <summary>may another copy of Yamato or the IPC socket ask for it</summary>
    public static bool IsExternal(string id) => Get(id) is CommandDef d && d.External;

    public static bool IsOn(Desk desk, string id) => id switch
    {
        "edit" => desk.EditMode,
        "clean" => desk.App.C.CleanDesktop,
        "pausebg" => desk.App.BgPaused,
        "autohold" => desk.Prof.AutoHold,
        "code" => desk.App.C.Style == Look.Code,
        "glass" => desk.App.C.Style == Look.Glass,
        "auto" => desk.App.P.Autostart,
        _ => false,
    };
    public static string Title(Desk desk, CommandDef d) { bool on = IsOn(desk, d.Id); return desk.App.C.T(on ? d.OnUa : d.Ua, on ? d.OnEn : d.En); }
    public static string Short(Desk desk, CommandDef d) { bool on = IsOn(desk, d.Id); return desk.App.C.T(on ? d.OnShortUa : d.ShortUa, on ? d.OnShortEn : d.ShortEn); }
    public static string Sub(Desk desk, CommandDef d) => desk.App.C.T(d.SubUa, d.SubEn);
    public static string IconOf(Desk desk, CommandDef d) => IsOn(desk, d.Id) ? d.OnIcon : d.Icon;
}
