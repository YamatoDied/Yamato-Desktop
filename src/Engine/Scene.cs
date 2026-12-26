using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Yamato;

/// <summary>the music for the living wallpapers: the targets come from the sound thread, the shown values follow (fast up, slow down)</summary>
static class Music
{
    public static readonly float[] Bars = new float[16], To = new float[16]; public static float Lv, B, M, H; public static volatile bool On;
    public static void Step(float dt)
    {
        float K(float cur, float to) => cur + (to - cur) * MathF.Min(1, dt * (to > cur ? 18 : 5));
        float l = 0, b = 0, m = 0, h = 0;
        for (int i = 0; i < 16; i++) { float v = On ? To[i] : 0; Bars[i] = K(Bars[i], v); l += v / 16; if (i < 4) b += v / 4; else if (i < 10) m += v / 6; else h += v / 6; }
        Lv = K(Lv, l); B = K(B, b); M = K(M, m); H = K(H, h);
    }
}

/// <summary>how the user tuned a scene</summary>
struct Tune { public float Speed, Zoom, Sat, Bright, Tint; public uint C1, C2; public static Tune Def => new() { Speed = 1, Zoom = 1, Sat = 1, Bright = 1, Tint = 0, C1 = Col.White, C2 = Col.White }; }

/// <summary>The living wallpapers: pure OpenGL 3.3 fragment shaders from wallpapers/*.glsl plus optional user shaders.</summary>
static unsafe class Scenes
{
    public sealed class Def { public string Key, Id, Ua, En, Group; public float Q = .6f; public uint Accent, Accent2; public bool User, Follow; }   // Follow: it looks at the cursor (App.Look) and is drawn point for point, because it is made of letters
    public static readonly Def[] All =
    {
        new() { Key = "glass", Group = "design", Id = "g2glass", Ua = "Кольорове скло", En = "Colour glass", Q = .5f, Accent = 0xFFFF6FA6, Accent2 = 0xFF6FA8FF },
        new() { Key = "aurora", Group = "land", Id = "g2aurora", Ua = "Сяйво над фіордом", En = "Aurora fjord", Q = .5f, Accent = 0xFF4DFFB0, Accent2 = 0xFFB58CFF },
        new() { Key = "silk", Group = "design", Id = "g2silk", Ua = "Шовк", En = "Silk", Accent = 0xFFFF5A8A, Accent2 = 0xFFFFC2A8 },
        new() { Key = "waves", Group = "design", Id = "g2waves", Ua = "Хвилі", En = "Waves", Accent = 0xFF8A78FF, Accent2 = 0xFFFF7A9A },
        new() { Key = "ocean", Group = "land", Id = "g2ocean", Ua = "Океан наживо", En = "Live ocean", Accent = 0xFFFFB070, Accent2 = 0xFF7FC4FF },
        new() { Key = "dunes", Group = "land", Id = "g2dune", Ua = "Дюни", En = "Dunes", Accent = 0xFFFFB46A, Accent2 = 0xFF7AB0FF },
        new() { Key = "nebula", Group = "space", Id = "g2nebula", Ua = "Глибока туманність", En = "Deep nebula", Q = .48f, Accent = 0xFF9A7BFF, Accent2 = 0xFFFF9A7A },
        new() { Key = "blackhole", Group = "space", Id = "g2bh", Ua = "Чорна діра", En = "Black hole", Q = .52f, Accent = 0xFFFF9A3D, Accent2 = 0xFFFFD9A0 },
        new() { Key = "blaze", Group = "space", Id = "blaze", Ua = "Сліпуча чорна діра", En = "Blazing black hole", Q = .52f, Accent = 0xFFE8ECFF, Accent2 = 0xFFFFB070 },
        new() { Key = "liquid", Group = "design", Id = "g2liquid", Ua = "Рідкий хром", En = "Liquid chrome", Q = .42f, Accent = 0xFFC79BFF, Accent2 = 0xFF7FD6FF },
        new() { Key = "rain", Group = "city", Id = "g2rain", Ua = "Дощ на склі", En = "Rain on glass", Q = .58f, Accent = 0xFFFFA050, Accent2 = 0xFF7AA8FF },
        new() { Key = "bokeh", Group = "city", Id = "g2bokeh", Ua = "Боке", En = "Bokeh", Q = .6f, Accent = 0xFFFFB070, Accent2 = 0xFFC58BFF },
        new() { Key = "synth", Group = "city", Id = "g2synth", Ua = "Нічна траса", En = "Night drive", Accent = 0xFFFF4FB8, Accent2 = 0xFFFFCF5A },
        new() { Key = "lava", Group = "design", Id = "g2lava", Ua = "Лава-лампа", En = "Lava lamp", Accent = 0xFFFF5A6A, Accent2 = 0xFFFFB03A },
        new() { Key = "dots", Group = "design", Id = "g2dots", Ua = "Крапки під музику", En = "Dot pulse", Q = 1, Accent = 0xFFFF2B2B, Accent2 = 0xFFFFFFFF },
        new() { Key = "mesh", Group = "design", Id = "mesh", Ua = "Градієнтна сітка", En = "Mesh gradient", Q = .7f, Accent = 0xFFFF4773, Accent2 = 0xFF5973FF },
        new() { Key = "eq", Group = "design", Id = "eq", Ua = "Еквалайзер", En = "Equalizer", Q = .8f, Accent = 0xFFFF3870, Accent2 = 0xFF4D80FF },
        new() { Key = "ridges", Group = "land", Id = "ridges", Ua = "Гори в тумані", En = "Misty ridges", Q = .7f, Accent = 0xFFFF8557, Accent2 = 0xFF6F8FD6 },
        new() { Key = "clouds", Group = "land", Id = "clouds", Ua = "Хмари на світанку", En = "Sunrise clouds", Q = .66f, Accent = 0xFFFFA070, Accent2 = 0xFF7B8DD8 },
        new() { Key = "warp", Group = "space", Id = "warp", Ua = "Політ крізь зорі", En = "Star flight", Q = .9f, Accent = 0xFF9C7BFF, Accent2 = 0xFF5CB0FF },
        new() { Key = "crystal", Group = "design", Id = "crystal", Ua = "Кристали", En = "Crystals", Q = .85f, Accent = 0xFF7A8CFF, Accent2 = 0xFFE63DB3 },
        new() { Key = "torii", Id = "torii", Ua = "Брама сонця", En = "Gate of the sun", Q = 0.78f, Accent = 0xFFFF987E, Accent2 = 0xFFE6BE83, Group = "land" },
        new() { Key = "fjord", Id = "fjord", Ua = "Скляне озеро", En = "Mirror lake", Q = 0.66f, Accent = 0xFF93EBD8, Accent2 = 0xFFFAB486, Group = "land" },
        new() { Key = "terrace", Id = "terrace", Ua = "Чайні пагорби", En = "Tea hills", Q = 0.78f, Accent = 0xFFCADA8A, Accent2 = 0xFF4DAD97, Group = "land" },
        new() { Key = "sakura", Id = "sakura", Ua = "Квітень у Кіото", En = "Kyoto in April", Q = 0.72f, Accent = 0xFFFF9DBE, Accent2 = 0xFFB0AAF6, Group = "land" },
        new() { Key = "taiga", Id = "taiga", Ua = "Ліс у тумані", En = "Deep in the pines", Q = 0.7f, Accent = 0xFF96D1BD, Accent2 = 0xFF679FA9, Group = "land" },
        new() { Key = "lighthouse", Id = "lighthouse", Ua = "Маяк", En = "Beacon", Q = 0.78f, Accent = 0xFFFFD088, Accent2 = 0xFF61A8CE, Group = "land" },
        new() { Key = "metro", Id = "metro", Ua = "Після опівночі", En = "After midnight", Q = 0.82f, Accent = 0xFFE481C4, Accent2 = 0xFF4AD6E4, Group = "city" },
        new() { Key = "local", Id = "local", Ua = "Останній потяг", En = "Last train", Q = 0.76f, Accent = 0xFFFFB473, Accent2 = 0xFFA186FE, Group = "city" },
        new() { Key = "grove", Id = "grove", Ua = "Бамбуковий гай", En = "Bamboo grove", Q = 0.66f, Accent = 0xFFC8ED97, Accent2 = 0xFF46CAAC, Group = "land" },
        new() { Key = "abyss", Id = "abyss", Ua = "Біолюмінесценція", En = "Bioluminescence", Q = 0.64f, Accent = 0xFF5CF6F0, Accent2 = 0xFFCE9AFF, Group = "land" },
        new() { Key = "snowfall", Id = "snowfall", Ua = "Снігова тиша", En = "Winter hush", Q = 0.69f, Accent = 0xFFC7DDF9, Accent2 = 0xFFFAAF7C, Group = "land" },
        new() { Key = "zen", Id = "zen", Ua = "Камені й пісок", En = "Zen garden", Q = 0.8f, Accent = 0xFFE6D4B2, Accent2 = 0xFF91ABA1, Group = "design" },
        new() { Key = "saturn", Id = "saturn", Ua = "Сатурн", En = "Saturn", Q = 0.77f, Accent = 0xFFF7CA9C, Accent2 = 0xFF95A9FC, Group = "space" },
        new() { Key = "corona", Id = "corona", Ua = "Затемнення", En = "Total eclipse", Q = 0.76f, Accent = 0xFFFFA454, Accent2 = 0xFFFFE0AE, Group = "space" },
        new() { Key = "orbits", Id = "orbits", Ua = "Планетарій", En = "Planetarium", Q = 0.83f, Accent = 0xFF80C6FF, Accent2 = 0xFFAF99EF, Group = "space" },
        new() { Key = "comets", Id = "comets", Ua = "Серпнева ніч", En = "Meteor shower", Q = 0.72f, Accent = 0xFF76DBFE, Accent2 = 0xFFCA82E7, Group = "space" },
        new() { Key = "horizon", Id = "horizon", Ua = "Блакитна планета", En = "Blue planet", Q = 0.67f, Accent = 0xFF75D9F2, Accent2 = 0xFF95ABFF, Group = "space" },
        new() { Key = "lunar", Id = "lunar", Ua = "Місячні дюни", En = "Lunar dunes", Q = 0.69f, Accent = 0xFFDAD5FF, Accent2 = 0xFFDE9AD8, Group = "space" },
        new() { Key = "jade", Id = "jade", Ua = "Золото й нефрит", En = "Gilded jade", Q = 0.64f, Accent = 0xFFFDC879, Accent2 = 0xFF66E5B3, Group = "design" },
        new() { Key = "pearls", Id = "pearls", Ua = "Мильні бульбашки", En = "Soap bubbles", Q = 0.78f, Accent = 0xFFB59DFA, Accent2 = 0xFF70F2F5, Group = "design" },
        new() { Key = "paper", Id = "paper", Ua = "Паперові хвилі", En = "Paper cuts", Q = 0.86f, Accent = 0xFFF1B485, Accent2 = 0xFFED7B78, Group = "design" },
        new() { Key = "mobile", Id = "mobile", Ua = "Майстерня форм", En = "Atelier", Q = 0.92f, Accent = 0xFFF6805F, Accent2 = 0xFFFFCB54, Group = "design" },
        new() { Key = "lagoon", Id = "lagoon", Ua = "Сонячне плесо", En = "Lagoon", Q = 0.62f, Accent = 0xFF75F5E4, Accent2 = 0xFF89BCFF, Group = "land" },
        new() { Key = "pulse", Id = "pulse", Ua = "Радіохвиля", En = "Frequency", Q = 0.89f, Accent = 0xFF8FBFFF, Accent2 = 0xFFC881FF, Group = "design" },
        new() { Key = "arcade", Id = "arcade", Ua = "Арки Марракеша", En = "Through the arches", Q = 0.85f, Accent = 0xFFF4AC71, Accent2 = 0xFFFF775D, Group = "city" },
        new() { Key = "lotus", Id = "lotus", Ua = "Кришталева квітка", En = "Crystal bloom", Q = 0.76f, Accent = 0xFFFF98AD, Accent2 = 0xFFE5A8FF, Group = "design" },
        new() { Key = "loom", Id = "loom", Ua = "Північний атлас", En = "Midnight satin", Q = 0.8f, Accent = 0xFF6EC3FF, Accent2 = 0xFFADAFFF, Group = "design" },
        new() { Key = "contour", Id = "contour", Ua = "Атлас висот", En = "Elevation", Q = 0.75f, Accent = 0xFFE5CA74, Accent2 = 0xFF59C6A7, Group = "design" },
        new() { Key = "prism", Id = "prism", Ua = "Скляна мозаїка", En = "Prismatic tiles", Q = 0.88f, Accent = 0xFFFA94C2, Accent2 = 0xFF88ADEE, Group = "design" },
        new() { Key = "mars", Id = "mars", Ua = "Червона планета", En = "Red planet", Q = 0.8f, Accent = 0xFFFF8A5C, Accent2 = 0xFFFFC79A, Group = "space" },
        new() { Key = "galaxy", Id = "galaxy", Ua = "Спіральна галактика", En = "Spiral galaxy", Q = 0.75f, Accent = 0xFF7FA6FF, Accent2 = 0xFFFFC48A, Group = "space" },
        new() { Key = "lavender", Id = "lavender", Ua = "Лавандове поле", En = "Lavender field", Q = 0.85f, Accent = 0xFFB48CFF, Accent2 = 0xFFFFB08A, Group = "land" },
        new() { Key = "meadow", Id = "meadow", Ua = "Літня галявина", En = "Summer meadow", Q = 0.85f, Accent = 0xFF6FCB5A, Accent2 = 0xFF6BB8FF, Group = "land" },
        new() { Key = "balloons", Id = "balloons", Ua = "Повітряні кулі", En = "Balloons at dawn", Q = 0.88f, Accent = 0xFFFF9E7A, Accent2 = 0xFF8FA0E0, Group = "land" },
        new() { Key = "lanterns", Id = "lanterns", Ua = "Небесні ліхтарики", En = "Sky lanterns", Q = 0.85f, Accent = 0xFFFFA04D, Accent2 = 0xFF9A7BE0, Group = "land" },
        new() { Key = "koi", Id = "koi", Ua = "Ставок із коропами", En = "Koi pond", Q = 0.85f, Accent = 0xFF3FD0B8, Accent2 = 0xFFFF8A4D, Group = "land" },
        new() { Key = "autumn", Id = "autumn", Ua = "Золота осінь", En = "Golden autumn", Q = 0.82f, Accent = 0xFFFFB04A, Accent2 = 0xFFE0663A, Group = "land" },
        new() { Key = "eye", Id = "eye", Ua = "Око з коду", En = "Eye of code", Q = 1, Follow = true, Accent = 0xFFE6ECFF, Accent2 = 0xFF8FA3C8, Group = "eyes" },
        new() { Key = "eyesharingan", Id = "eyesharingan", Ua = "Шарінган", En = "Sharingan", Q = 1, Follow = true, Accent = 0xFFFF2A32, Accent2 = 0xFFFF9A8C, Group = "naruto" },
        new() { Key = "eyeawake", Id = "eyeawake", Ua = "Пробудження шарінгана", En = "Sharingan awakens", Q = 1, Follow = true, Accent = 0xFFFF3038, Accent2 = 0xFFC8D2E6, Group = "naruto" },
        new() { Key = "eyeitachi", Id = "eyeitachi", Ua = "Мангекьо Ітачі", En = "Mangekyo of Itachi", Q = 1, Follow = true, Accent = 0xFFFF1E2A, Accent2 = 0xFFB8C0D8, Group = "naruto" },
        new() { Key = "eyesasuke", Id = "eyesasuke", Ua = "Мангекьо Саске", En = "Mangekyo of Sasuke", Q = 1, Follow = true, Accent = 0xFFFF2230, Accent2 = 0xFF9AA8FF, Group = "naruto" },
        new() { Key = "eyeeternal", Id = "eyeeternal", Ua = "Вічний мангекьо Саске", En = "Eternal Mangekyo of Sasuke", Q = 1, Follow = true, Accent = 0xFFFF2230, Accent2 = 0xFFB070FF, Group = "naruto" },
        new() { Key = "eyekamui", Id = "eyekamui", Ua = "Камуї Какаші", En = "Kamui of Kakashi", Q = 1, Follow = true, Accent = 0xFFFF3036, Accent2 = 0xFF9FB4D8, Group = "naruto" },
        new() { Key = "eyeobito", Id = "eyeobito", Ua = "Обіто під маскою", En = "Obito behind the mask", Q = 1, Follow = true, Accent = 0xFFFF3A20, Accent2 = 0xFFFF9A3C, Group = "naruto" },
        new() { Key = "eyemadara", Id = "eyemadara", Ua = "Вічний мангекьо Мадари", En = "Eternal Mangekyo of Madara", Q = 1, Follow = true, Accent = 0xFFFF2428, Accent2 = 0xFF6C86FF, Group = "naruto" },
        new() { Key = "eyeshisui", Id = "eyeshisui", Ua = "Мангекьо Шісуї", En = "Mangekyo of Shisui", Q = 1, Follow = true, Accent = 0xFFFF3032, Accent2 = 0xFF7CFFB0, Group = "naruto" },
        new() { Key = "eyeizuna", Id = "eyeizuna", Ua = "Мангекьо Ізуни", En = "Mangekyo of Izuna", Q = 1, Follow = true, Accent = 0xFFFF262C, Accent2 = 0xFFD8DCE8, Group = "naruto" },
        new() { Key = "eyesarada", Id = "eyesarada", Ua = "Мангекьо Саради", En = "Mangekyo of Sarada", Q = 1, Follow = true, Accent = 0xFFFF3448, Accent2 = 0xFFFFC0C8, Group = "naruto" },
        new() { Key = "eyeindra", Id = "eyeindra", Ua = "Око Індри", En = "Eye of Indra", Q = 1, Follow = true, Accent = 0xFFFF2C36, Accent2 = 0xFFB090FF, Group = "naruto" },
        new() { Key = "eyerinnegan", Id = "eyerinnegan", Ua = "Рінеган", En = "Rinnegan", Q = 1, Follow = true, Accent = 0xFFB8A4F0, Accent2 = 0xFF7C68C8, Group = "naruto" },
        new() { Key = "eyerinnesasuke", Id = "eyerinnesasuke", Ua = "Рінеган Саске", En = "Rinnegan of Sasuke", Q = 1, Follow = true, Accent = 0xFFA070FF, Accent2 = 0xFFFF4A58, Group = "naruto" },
        new() { Key = "eyerinnesharingan", Id = "eyerinnesharingan", Ua = "Рінне-шарінган", En = "Rinne Sharingan", Q = 1, Follow = true, Accent = 0xFFFF2A3A, Accent2 = 0xFFFFB8A0, Group = "naruto" },
        new() { Key = "eyebyakugan", Id = "eyebyakugan", Ua = "Бьякуган", En = "Byakugan", Q = 1, Follow = true, Accent = 0xFFD8D4F8, Accent2 = 0xFF9AA0D8, Group = "naruto" },
        new() { Key = "eyetenseigan", Id = "eyetenseigan", Ua = "Тенсейган", En = "Tenseigan", Q = 1, Follow = true, Accent = 0xFF4CE8FF, Accent2 = 0xFFF0FFD8, Group = "naruto" },
        new() { Key = "eyejougan", Id = "eyejougan", Ua = "Джьоган Боруто", En = "Jogan of Boruto", Q = 1, Follow = true, Accent = 0xFF78D8FF, Accent2 = 0xFF1E3C78, Group = "naruto" },
        new() { Key = "eyeisshiki", Id = "eyeisshiki", Ua = "Око Іссікі", En = "Eye of Isshiki", Q = 1, Follow = true, Accent = 0xFFFFC030, Accent2 = 0xFFFF7A18, Group = "naruto" },
        new() { Key = "eyesage", Id = "eyesage", Ua = "Режим мудреця", En = "Sage Mode", Q = 1, Follow = true, Accent = 0xFFFFC020, Accent2 = 0xFFFF6A1C, Group = "naruto" },
        new() { Key = "eyeshukaku", Id = "eyeshukaku", Ua = "Шукаку", En = "Shukaku", Q = 1, Follow = true, Accent = 0xFFFFC850, Accent2 = 0xFFD8A050, Group = "naruto" },
        new() { Key = "eyekurama", Id = "eyekurama", Ua = "Курама за ґратами", En = "Kurama in the cage", Q = 1, Follow = true, Accent = 0xFFFF6A1C, Accent2 = 0xFFFFC070, Group = "naruto" },
        new() { Key = "eyedenji", Id = "eyedenji", Ua = "Денджі: Людина-бензопила", En = "Denji: Chainsaw Man", Q = 1, Follow = true, Accent = 0xFFFF6A2A, Accent2 = 0xFFFFC27A, Group = "anime" },
        new() { Key = "eyemakima", Id = "eyemakima", Ua = "Макіма", En = "Makima", Q = 1, Follow = true, Accent = 0xFFFFB830, Accent2 = 0xFFFF5A4A, Group = "anime" },
        new() { Key = "eyepower", Id = "eyepower", Ua = "Павер", En = "Power", Q = 1, Follow = true, Accent = 0xFFFFC020, Accent2 = 0xFFFF6A3A, Group = "anime" },
        new() { Key = "eyegojo", Id = "eyegojo", Ua = "Шість очей Ґоджо", En = "Six Eyes of Gojo", Q = 1, Follow = true, Accent = 0xFF5CCBFF, Accent2 = 0xFFEAF8FF, Group = "anime" },
        new() { Key = "eyeghoul", Id = "eyeghoul", Ua = "Канекі: какуган", En = "Kaneki: kakugan", Q = 1, Follow = true, Accent = 0xFFFF2030, Accent2 = 0xFF8A0A18, Group = "anime" },
        new() { Key = "eyegeass", Id = "eyegeass", Ua = "Лелуш: Ґіас", En = "Lelouch: Geass", Q = 1, Follow = true, Accent = 0xFFFF3A7A, Accent2 = 0xFFA050FF, Group = "anime" },
        new() { Key = "eyeciel", Id = "eyeciel", Ua = "Сіель: печать Себастьяна", En = "Ciel: the seal of Sebastian", Q = 1, Follow = true, Accent = 0xFFC070FF, Accent2 = 0xFFF4DCFF, Group = "anime" },
        new() { Key = "eyebradley", Id = "eyebradley", Ua = "Кінг Бредлі: Уроборос", En = "King Bradley: Ouroboros", Q = 1, Follow = true, Accent = 0xFFFF3A30, Accent2 = 0xFFFFB0A0, Group = "anime" },
        new() { Key = "eyeai", Id = "eyeai", Ua = "Ай Хошіно: зірка", En = "Ai Hoshino: the star", Q = 1, Follow = true, Accent = 0xFFFF6ADC, Accent2 = 0xFFB08CFF, Group = "anime" },
        new() { Key = "eyeaqua", Id = "eyeaqua", Ua = "Аква Хошіно: чорна зірка", En = "Aqua Hoshino: the black star", Q = 1, Follow = true, Accent = 0xFF3A9CFF, Accent2 = 0xFF9AD8FF, Group = "anime" },
        new() { Key = "eyekokushibo", Id = "eyekokushibo", Ua = "Кокушібо: перший місяць", En = "Kokushibo: Upper Moon One", Q = 1, Follow = true, Accent = 0xFFFFC83C, Accent2 = 0xFFFF3428, Group = "anime" },
        new() { Key = "eyeakaza", Id = "eyeakaza", Ua = "Акадза: третій місяць", En = "Akaza: Upper Moon Three", Q = 1, Follow = true, Accent = 0xFFFFD23C, Accent2 = 0xFF7CC8FF, Group = "anime" },
        new() { Key = "eyedoma", Id = "eyedoma", Ua = "Доума: другий місяць", En = "Doma: Upper Moon Two", Q = 1, Follow = true, Accent = 0xFFFF7AC8, Accent2 = 0xFF7CFFD8, Group = "anime" },
        new() { Key = "eyejinwoo", Id = "eyejinwoo", Ua = "Сон Джіну: Монарх тіней", En = "Sung Jinwoo: Shadow Monarch", Q = 1, Follow = true, Accent = 0xFF7A6CFF, Accent2 = 0xFF4CC8FF, Group = "anime" },
        new() { Key = "eyetitan", Id = "eyetitan", Ua = "Ерен: око титана", En = "Eren: eye of a titan", Q = 1, Follow = true, Accent = 0xFF4CFFA8, Accent2 = 0xFFD8785A, Group = "anime" },
        new() { Key = "eyeshinigami", Id = "eyeshinigami", Ua = "Очі бога смерті", En = "Eyes of a shinigami", Q = 1, Follow = true, Accent = 0xFFFF2436, Accent2 = 0xFFFF8A7A, Group = "anime" },
        new() { Key = "eyeblue", Id = "eyeblue", Ua = "Крижане око", En = "Eye of ice", Q = 1, Follow = true, Accent = 0xFF5CC8FF, Accent2 = 0xFFE4F6FF, Group = "eyes" },
        new() { Key = "eyegreen", Id = "eyegreen", Ua = "Око в терміналі", En = "Terminal eye", Q = 1, Follow = true, Accent = 0xFF4CF08A, Accent2 = 0xFFC8FFD8, Group = "eyes" },
        new() { Key = "eyetired", Id = "eyetired", Ua = "Втомлене око", En = "Tired eye", Q = 1, Follow = true, Accent = 0xFFA9BEFF, Accent2 = 0xFF9A7FE8, Group = "eyes" },
        new() { Key = "eyeclaw", Id = "eyeclaw", Ua = "Подряпане око", En = "Scratched eye", Q = 1, Follow = true, Accent = 0xFFFF4048, Accent2 = 0xFFE8ECF6, Group = "eyes" },
        new() { Key = "eyecat", Id = "eyecat", Ua = "Котяче око", En = "Eye of a cat", Q = 1, Follow = true, Accent = 0xFFC8F060, Accent2 = 0xFFFFE08A, Group = "eyes" },
        new() { Key = "eyedragon", Id = "eyedragon", Ua = "Око дракона", En = "Eye of a dragon", Q = 1, Follow = true, Accent = 0xFFFFA028, Accent2 = 0xFF4FD88A, Group = "eyes" },
        new() { Key = "eyegalaxy", Id = "eyegalaxy", Ua = "Око-галактика", En = "Galaxy eye", Q = 1, Follow = true, Accent = 0xFF9A8CFF, Accent2 = 0xFFFF9AD0, Group = "eyes" },
        new() { Key = "eyesauron", Id = "eyesauron", Ua = "Око Саурона", En = "Eye of Sauron", Q = 1, Follow = true, Accent = 0xFFFF7A18, Accent2 = 0xFFFFD060, Group = "eyes" },
    };
    public static readonly List<Def> UserDefs = new();
    /// <summary>the eyes of code stand together at the end of the list</summary>
    public static readonly int FirstEye = Array.FindIndex(All, d => d.Follow);
    public static Def Find(string key)
    {
        foreach (Def d in All) if (d.Key == key || d.Id == key) return d;
        foreach (Def d in UserDefs) if (d.Key == key || d.Id == key) return d;
        return All[0];
    }

    static readonly Dictionary<string, string> src = new(); static string head = "", common = "", gradeMain = "";
    sealed class Prog { public uint P; public int R, T, M, D, A, G1, G2, GQ, Tap; }
    static readonly Dictionary<string, Prog> progs = new(); static uint spec, noise, vao; static readonly byte[] specB = new byte[16];
    public const string VS = "#version 330 core\nvoid main(){ vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2); gl_Position = vec4(p*2.0 - 1.0, 0.0, 1.0); }";

    public static IEnumerable<string> Keys => src.Keys;
    static readonly HashSet<string> native = new();
    public static bool Hdr(string key) => native.Contains(key);
    public static void Init()
    {
        var asm = typeof(Scenes).Assembly;
        string Res(string n) { using Stream s = asm.GetManifestResourceStream(n); using StreamReader r = new(s); return r.ReadToEnd(); }
        head = Res("scenes/_header.glsl");
        common = Res("scenes/common.glsl");
        gradeMain = Res("scenes/_grade.glsl");
        src.Clear(); native.Clear();
        foreach (string rn in asm.GetManifestResourceNames())
        {
            if (!rn.StartsWith("scenes/", StringComparison.Ordinal) || !rn.EndsWith(".glsl", StringComparison.Ordinal)) continue;
            string name = rn.Substring(7, rn.Length - 12);
            if (name.StartsWith("_", StringComparison.Ordinal) || name == "common") continue;
            string text = Res(rn);
            if (text.StartsWith("#base ", StringComparison.Ordinal))
            {
                int e = text.IndexOf('\n');
                string baseName = (e < 0 ? text.Substring(6) : text.Substring(6, e - 6)).Trim();
                string rest = e < 0 ? "" : text.Substring(e + 1);
                text = OnBase(rest, Res("scenes/" + baseName + ".glsl"));
            }
            src[name] = text; native.Add(name);
        }
        uint v; GL.GenVertexArrays(1, &v); vao = v;
        spec = GL.Texture(GL.LINEAR); GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1); fixed (byte* p = specB) GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.R8, 16, 1, 0, GL.RED, GL.UBYTE, p);
        const int n = 256; byte[] c = new byte[n * n], o = new byte[n * n * 4]; uint q = 20260; int k = 0;
        for (int i = 0; i < c.Length; i++) { q = unchecked((uint)((ulong)q * 1664525 + 1013904223)); c[i] = (byte)(q >> 24); }
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int x1 = (x + 1) % n, y1 = (y + 1) % n; o[k++] = c[y * n + x]; o[k++] = c[y * n + x1]; o[k++] = c[y1 * n + x]; o[k++] = c[y1 * n + x1]; }
        noise = GL.Texture(GL.NEAREST, GL.REPEAT); fixed (byte* p = o) GL.TexImage2D(GL.TEXTURE_2D, 0, (int)GL.RGBA8, n, n, 0, GL.RGBA, GL.UBYTE, p);
    }

    /// <summary>a scene that begins with "#base name": its text comes before the base, or at the line //KIND of it, when the base has one (then it can use the tools above that line)</summary>
    static string OnBase(string kind, string of)
    {
        int at = of.IndexOf("//KIND\n", StringComparison.Ordinal);
        return at < 0 ? kind + "\n#line 1 1\n" + of : of.Substring(0, at) + kind + "\n" + of.Substring(at + 7);
    }

    public static string WallpapersDir(string dataDir) => Path.Combine(dataDir, "wallpapers");
    public static void EnsureWallpapersDir(string dataDir)
    {
        try
        {
            if (string.IsNullOrEmpty(dataDir)) return;
            string dir = dataDir.EndsWith("wallpapers", StringComparison.OrdinalIgnoreCase) ? dataDir : WallpapersDir(dataDir);
            Directory.CreateDirectory(dir);
            string readme = Path.Combine(dir, "README.txt");
            if (!File.Exists(readme))
                File.WriteAllText(readme,
                    "Yamato Desktop — Папка ваших шпалер / User Wallpapers Folder\r\n\r\n" +
                    "Покладіть сюди свої файли, і вони автоматично з'являться у Налаштуваннях -> Шпалери:\r\n" +
                    "Drop your files here and they will appear automatically in Settings -> Wallpapers:\r\n" +
                    "  • Фото / Pictures: .jpg .jpeg .png .bmp .webp\r\n" +
                    "  • Відео / Videos: .mp4 .webm .mkv .mov\r\n" +
                    "  • GPU-шейдери / Custom GLSL shaders: .glsl\r\n");
        }
        catch (Exception err) { Log.Once("wallpapers: readme", err); }
    }

    static string PortableWallpapersDir()
    {
        try
        {
            string p = Path.Combine(AppContext.BaseDirectory, "wallpapers");
            return Directory.Exists(p) ? p : "";
        }
        catch (Exception) { return ""; }
    }
    static bool SameDir(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
    }

    static readonly HashSet<string> mediaExts = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".mp4", ".webm", ".mkv", ".mov" };
    public static void LoadUserScenes(string dir)
    {
        UserDefs.Clear();
        foreach (string k in new List<string>(src.Keys)) if (k.StartsWith("user:", StringComparison.Ordinal)) { src.Remove(k); native.Remove(k); if (progs.Remove(k, out Prog old)) GL.DeleteProgram(old.P); }
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void ScanGlsl(string folder, bool skipBuiltins)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            try
            {
                string[] files = Directory.GetFiles(folder, "*.glsl");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string f in files)
                {
                    string stem = Path.GetFileNameWithoutExtension(f);
                    if (string.IsNullOrEmpty(stem) || stem.StartsWith("_", StringComparison.Ordinal) || stem.Equals("common", StringComparison.OrdinalIgnoreCase)) continue;
                    if (skipBuiltins && Array.Exists(All, d => d.Key.Equals(stem, StringComparison.OrdinalIgnoreCase))) continue;
                    string key = "user:" + stem;
                    if (!seenKeys.Add(key)) continue;
                    string text = File.ReadAllText(f);
                    if (text.StartsWith("#base ", StringComparison.Ordinal))
                    {
                        int e = text.IndexOf('\n');
                        string baseName = (e < 0 ? text.Substring(6) : text.Substring(6, e - 6)).Trim();
                        string rest = e < 0 ? "" : text.Substring(e + 1);
                        if (src.TryGetValue(baseName, out string baseSrc)) text = OnBase(rest, baseSrc);
                    }
                    src[key] = text; native.Add(key);
                    UserDefs.Add(new Def { Key = key, Id = key, Ua = stem, En = stem, Q = .6f, Accent = Theme.AccentCyan, Accent2 = Theme.AccentViolet, User = true });
                }
            }
            catch (Exception e) { Log.Add("user scenes: " + e.Message); }
        }
        ScanGlsl(dir, skipBuiltins: false);
        string port = PortableWallpapersDir();
        if (port != "" && !SameDir(dir, port)) ScanGlsl(port, skipBuiltins: true);
    }

    public static List<string> UserWallpapers(string dir)
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void ScanMedia(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
            try
            {
                foreach (string f in Directory.GetFiles(folder))
                    if (mediaExts.Contains(Path.GetExtension(f)) && seen.Add(Path.GetFullPath(f))) list.Add(f);
            }
            catch (Exception err) { Log.Once("wallpapers: scan folder", err); }
        }
        ScanMedia(dir);
        string port = PortableWallpapersDir();
        if (port != "" && !SameDir(dir, port)) ScanMedia(port);
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    public static bool VerifyAll(out List<string> errors, Func<string, bool> wanted = null)
    {
        errors = new List<string>();
        foreach (Def d in All)
        {
            if (wanted != null && !wanted(d.Key)) continue;
            try { GL.DeleteProgram(Make(d.Key).P); }
            catch (Exception e) { errors.Add($"{d.Key}: {e.Message.Replace('\n', ' ')}"); }
        }
        return errors.Count == 0;
    }

    static Prog Get(string key)
    {
        if (progs.TryGetValue(key, out Prog r)) return r;
        try { return progs[key] = Make(key); }
        catch (Exception e) when (key != "glass") { Log.Add("scene " + key + " does not compile: " + e.Message.Replace('\n', ' ')); return progs[key] = Make("glass"); }
    }
    static Prog Make(string key)
    {
        if (!src.TryGetValue(key, out string s)) throw new Exception("no such scene: " + key);
        string body = Regex.Replace(s.Replace("gl_FragCoord", "ydFC"), @"void\s+main\s*\(\s*\)", "void sceneMain()");
        string full = "#version 330 core\nout vec4 ydOut;\n" + head + "\n" + common + "\n#line 1 1\n" + body.Replace("gl_FragColor", "ydOut").Replace("texture2D(", "texture(") + "\n" + gradeMain;
        var r = new Prog { P = GL.Program(VS, full) }; GL.UseProgram(r.P); int L(string n) => GL.Loc(r.P, n);
        r.R = L("R"); r.T = L("T"); r.M = L("M"); r.D = L("D"); r.A = L("A"); r.G1 = L("G1"); r.G2 = L("G2"); r.GQ = L("GQ"); r.Tap = L("TAP"); GL.Uniform1i(L("S"), 0); GL.Uniform1i(L("N"), 1);
        return r;
    }
    /// <summary>the scenes that are not shown any more give their program back</summary>
    public static void Keep(HashSet<string> used) { foreach (string k in new List<string>(progs.Keys)) if (!used.Contains(k)) { GL.DeleteProgram(progs[k].P); progs.Remove(k); } }

    public const double Pace = 1.6;
    public static bool Reacts;
    /// <summary>the click on the desktop that the eyes feel: 1 = just now, then it falls to 0. TapSum: its sum over time, so what turns after a click never turns back (App.Click)</summary>
    public static float Tap, TapSum;
    /// <summary>how far a held button has turned the iris, in radians: 0 when the eye is left alone (App.StepEye)</summary>
    public static float Turn;
    public static void Draw(string key, int w, int h, double time, float mx, float my, float day, in Tune t)
    {
        Prog p = Get(key); GL.UseProgram(p.P); GL.BindVertexArray(vao);
        bool hear = Reacts || Find(key).Key is "dots" or "eq"; float k = hear ? 1 : 0;
        for (int i = 0; i < 16; i++) specB[i] = (byte)(Math.Clamp(Music.Bars[i] * k, 0, 1) * 255);
        GL.Bind(0, spec); GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1); fixed (byte* b = specB) GL.TexSubImage2D(GL.TEXTURE_2D, 0, 0, 0, 16, 1, GL.RED, GL.UBYTE, b);
        GL.Bind(1, noise); GL.Uniform2f(p.R, w, h); GL.Uniform1f(p.T, (float)(time % 14400 * t.Speed * Pace)); GL.Uniform2f(p.M, mx, my); GL.Uniform1f(p.D, day); GL.Uniform3f(p.Tap, Tap, TapSum, Turn); GL.Uniform4f(p.A, Music.Lv * k, Music.B * k, Music.M * k, Music.H * k);
        void C(int l, uint c) => GL.Uniform3f(l, (c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
        C(p.G1, t.C1); C(p.G2, t.C2); GL.Uniform4f(p.GQ, t.Tint, t.Sat, t.Bright, t.Zoom); GL.DrawArrays(GL.TRIANGLES, 0, 3);
    }
    public static void FullScreen() { GL.BindVertexArray(vao); GL.DrawArrays(GL.TRIANGLES, 0, 3); }

    static readonly Target sHdr = new(true); static readonly Target[] sGlow = { new(true), new(true), new(true), new(true), new(true) };
    public static void Render(string key, Target dst, int w, int h, double time, float mx, float my, float day, in Tune t) => Render(key, sHdr, sGlow, dst, w, h, time, mx, my, day, t);
    public static void Render(string key, Target hdr, Target[] glow, Target dst, int w, int h, double time, float mx, float my, float day, in Tune t, bool bloom = true)
    {
        if (!Hdr(key)) { dst.Fit(w, h); dst.Use(); Draw(key, w, h, time, mx, my, day, t); return; }
        hdr.Fit(w, h); hdr.Use(); Draw(key, w, h, time, mx, my, day, t);
        if (bloom) Post.Bloom(hdr, glow);
        dst.Fit(w, h); dst.Use(); Post.Resolve(hdr.Tex, bloom ? glow[0].Tex : 0, w, h, (float)(time % 64));
    }
}

/// <summary>copies a picture to the screen and makes the blurred copy for the glass</summary>
static unsafe class Post
{
    static uint copy, down, up, pic, pre, gup, res; static int cK, cD, dO, uO, pO, pC, pF, pB, preO, gupO, resO, resF;
    public static void Init()
    {
        const string H = "#version 330 core\nout vec4 o; uniform sampler2D S; uniform vec4 O;\n";
        pre = GL.Program(Scenes.VS, H + "void main(){ vec2 u = gl_FragCoord.xy*O.xy, d = O.zw; vec3 c = (texture(S, u + d*vec2(-1,-1)).rgb + texture(S, u + d*vec2(1,-1)).rgb + texture(S, u + d*vec2(-1,1)).rgb + texture(S, u + d).rgb)*.25;" +
            " float l = max(max(c.r, c.g), c.b), s = clamp(l - .5, 0.0, .7); s = s*s/1.4; o = vec4(c*max(s, l - .85)/max(l, 1e-4), 1.0); }"); preO = GL.Loc(pre, "O");
        gup = GL.Program(Scenes.VS, H + "void main(){ vec2 u = gl_FragCoord.xy*O.xy, d = O.zw; o = vec4((texture(S, u - d).rgb + texture(S, u + vec2(d.x, -d.y)).rgb + texture(S, u + vec2(-d.x, d.y)).rgb + texture(S, u + d).rgb)*.25, 1.0); }"); gupO = GL.Loc(gup, "O");
        res = GL.Program(Scenes.VS, H + "uniform sampler2D B; uniform float F;\n" +
            "float ign(vec2 p){ return fract(52.9829189*fract(dot(p, vec2(.06711056, .00583715)))); }\n" +
            "void main(){ vec2 u = gl_FragCoord.xy*O.xy; vec3 c = max(texture(S, u).rgb, 0.0) + texture(B, u).rgb*O.z;" +
            " float m = max(max(c.r, c.g), c.b); c += max(m - 1.0, 0.0)*.16; m = max(max(c.r, c.g), c.b);" +
            " const float k = .72; if (m > k) c *= (k + (1.0 - k)*(1.0 - exp(-(m - k)/(1.0 - k))))/m;" +
            " c += (ign(gl_FragCoord.xy + F*5.588) + ign(gl_FragCoord.xy + F*9.137 + 31.0) - 1.0)/255.0; o = vec4(clamp(c, 0.0, 1.0), 1.0); }"); resO = GL.Loc(res, "O"); resF = GL.Loc(res, "F"); GL.UseProgram(res); GL.Uniform1i(GL.Loc(res, "B"), 1);
        copy = GL.Program(Scenes.VS, H + "uniform float D; void main(){ o = vec4(texture(S, gl_FragCoord.xy*O.xy).rgb*(1.0 - D), 1.0); }"); cK = GL.Loc(copy, "O"); cD = GL.Loc(copy, "D");
        down = GL.Program(Scenes.VS, H + "void main(){ vec2 u = gl_FragCoord.xy*O.xy, d = O.zw; o = (texture(S, u)*4.0 + texture(S, u - d) + texture(S, u + d) + texture(S, u + vec2(d.x, -d.y)) + texture(S, u - vec2(d.x, -d.y)))/8.0; }"); dO = GL.Loc(down, "O");
        up = GL.Program(Scenes.VS, H + "void main(){ vec2 u = gl_FragCoord.xy*O.xy, d = O.zw; o = (texture(S, u + vec2(-d.x*2.0, 0)) + texture(S, u + vec2(-d.x, d.y))*2.0 + texture(S, u + vec2(0, d.y*2.0)) + texture(S, u + d)*2.0 + texture(S, u + vec2(d.x*2.0, 0)) + texture(S, u + vec2(d.x, -d.y))*2.0 + texture(S, u + vec2(0, -d.y*2.0)) + texture(S, u - d)*2.0)/12.0; }"); uO = GL.Loc(up, "O");
        pic = GL.Program(Scenes.VS, H + "uniform vec4 C; uniform float F, B; void main(){ vec2 u = gl_FragCoord.xy*O.xy; if (F > .5) u.y = 1.0 - u.y; u = C.xy + u*C.zw; vec2 e = step(abs(u - .5), vec2(.5)); o = vec4(texture(S, u).rgb*e.x*e.y*B, 1.0); }"); pO = GL.Loc(pic, "O"); pC = GL.Loc(pic, "C"); pF = GL.Loc(pic, "F"); pB = GL.Loc(pic, "B");
    }
    public static void Copy(uint tex, int w, int h, float dark = 0) { GL.UseProgram(copy); GL.Uniform4f(cK, 1f / w, 1f / h, 0, 0); GL.Uniform1f(cD, dark); GL.Bind(0, tex); Scenes.FullScreen(); }
    public static void Picture(uint tex, int tw, int th, int w, int h, int fit, bool flip, float bright)
    {
        GL.UseProgram(pic); float a = (float)tw / th / ((float)w / h), x = 1, y = 1; if (fit == 0) { if (a > 1) x = 1 / a; else y = a; } else if (fit == 1) { if (a > 1) y = a; else x = 1 / a; }
        GL.Uniform4f(pO, 1f / w, 1f / h, 0, 0); GL.Uniform4f(pC, .5f - x / 2, .5f - y / 2, x, y); GL.Uniform1f(pF, flip ? 1 : 0); GL.Uniform1f(pB, bright); GL.Bind(0, tex); Scenes.FullScreen();
    }
    public static void Bloom(Target hdr, Target[] g)
    {
        uint src = hdr.Tex; int sw = hdr.W, sh = hdr.H;
        for (int i = 0; i < g.Length; i++)
        {
            g[i].Fit(Math.Max(4, hdr.W >> (i + 1)), Math.Max(4, hdr.H >> (i + 1))); g[i].Use();
            if (i == 0) { GL.UseProgram(pre); GL.Uniform4f(preO, 1f / g[i].W, 1f / g[i].H, .5f / sw, .5f / sh); }
            else { GL.UseProgram(down); GL.Uniform4f(dO, 1f / g[i].W, 1f / g[i].H, 1f / sw, 1f / sh); }
            GL.Bind(0, src); Scenes.FullScreen(); src = g[i].Tex; sw = g[i].W; sh = g[i].H;
        }
        GL.UseProgram(gup); GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE);
        for (int i = g.Length - 2; i >= 0; i--) { g[i].Use(); GL.Uniform4f(gupO, 1f / g[i].W, 1f / g[i].H, .5f / g[i + 1].W, .5f / g[i + 1].H); GL.Bind(0, g[i + 1].Tex); Scenes.FullScreen(); }
        GL.Disable(GL.BLEND);
    }
    public static void Resolve(uint hdr, uint glow, int w, int h, float f)
    {
        GL.UseProgram(res); GL.Uniform4f(resO, 1f / w, 1f / h, glow == 0 ? 0f : .085f, 0); GL.Uniform1f(resF, f); GL.Bind(1, glow); GL.Bind(0, hdr); Scenes.FullScreen();
    }
    public static void Blur(Target from, Target[] t, int w, int h)
    {
        uint src = from.Tex; int sw = from.W, sh = from.H;
        GL.UseProgram(down);
        for (int i = 0; i < t.Length; i++) { t[i].Fit(Math.Max(8, w >> (i + 2)), Math.Max(8, h >> (i + 2))); t[i].Use(); GL.Uniform4f(dO, 1f / t[i].W, 1f / t[i].H, 1f / t[i].W / 2, 1f / t[i].H / 2); GL.Bind(0, src); Scenes.FullScreen(); src = t[i].Tex; }
        GL.UseProgram(up);
        for (int i = t.Length - 2; i >= 1; i--) { t[i].Use(); GL.Uniform4f(uO, 1f / t[i].W, 1f / t[i].H, .5f / t[i + 1].W, .5f / t[i + 1].H); GL.Bind(0, src); Scenes.FullScreen(); src = t[i].Tex; }
    }
}
