using System;
using System.Collections.Generic;

namespace Yamato;

/// <summary>Settings page "Clock": designs and options of the big clock.</summary>
sealed partial class Panel
{
    string clockNotice = "";

    void SetClockPosition(int anchor = -1, int w = 0, int h = 0)
    {
        clockNotice = desk.PositionClock(anchor, w, h) ? "" : T("Бракує місця для цього розміру.", "There is no room for this size.");
        if (View != null) View.Dirty = true;
    }

    float ClockPage()
    {
        float y = 74 - scroll;
        thumbWant = false; bool made = false;
        var main = app.Views.Find(v => v.Main) ?? app.Views[0];
        var (a, b) = desk.Colors(main);
        Place clock = desk.Standing("clock"); if (clock?.Stk != null) clock = null;
        bool stacked = clock == null && desk.Has("clock");
        bool locked = stacked || clock?.Pinned == true;
        float px = X0 + 14;
        c.Rect(X0, y, WW, 136, 16, Theme.BgElevated);
        c.Line(X0, y, WW, 136, 16, 1, Theme.BorderHairline);
        void Format(bool twelve) { C.H12 = twelve; app.Save(); app.Animate(.35); }
        px += Chip("h120", "24 " + T("год", "h"), null, px, y+14, !C.H12, () => Format(false)) + 7;
        px += Chip("h121", "12 " + T("год", "h"), null, px, y+14, C.H12, () => Format(true)) + 7;
        Chip("sec", T("Секунди", "Seconds"), C.Sec ? Ico.Check : null, px, y+14, C.Sec, () => { C.Sec = !C.Sec; app.Save(); app.Animate(.35); });
        HighlightIf("h12",y,54);
        if (locked)
        {
            c.Text(stacked ? T("Годинник у стопці", "Clock is in a stack") : T("Годинник закріплено", "Clock is pinned"),
                X0+16,y+79,14,Theme.InkPrimary,2);
            Chip("clockManage", T("Керувати віджетами", "Manage widgets"), Ico.Grid, X0+14, y+91, false, () => Go("wid:clock"));
        }
        else if (clock == null || C.CleanDesktop)
        {
            c.Text(T("На столі зараз немає видимого годинника.", "There is no visible clock on this desktop."), X0+16, y+76, 13, Theme.InkSecondary);
            Chip("clockAdd", clock == null ? T("Додати годинник", "Add clock") : T("Показати віджети", "Show widgets"),
                Ico.Clock, X0+14, y+89, false, () => SetClockPosition());
        }
        else
        {
            c.Text(T("Розмір", "Size"), X0+16,y+74,12,Theme.InkSecondary,2);
            px = X0+14;
            foreach (var size in Widget.Get("clock").Sizes)
            {
                var (w,h) = size;
                px += Chip("clockSize"+w+h, w+" × "+h, null, px,y+86,clock.W==w && clock.H==h,() => SetClockPosition(-1,w,h))+7;
            }
            float x = X0+WW-169;
            c.Text(T("Положення", "Position"), x+77,y+22,12,Theme.InkSecondary,2,1);
            var grid = Desk.GridOf(app.Views.Find(v => v.Id == clock.Mon) ?? main);
            int col = (int)Math.Clamp(MathF.Round(2f*clock.X/Math.Max(1,grid.Sx-clock.W*Desk.K)),0,2);
            int row = (int)Math.Clamp(MathF.Round(2f*clock.Y/Math.Max(1,grid.Sy-clock.H*Desk.K)),0,2);
            for (int i=0; i<9; i++)
            {
                int index = i;
                float bx=x+i%3*52, by=y+32+i/3*31;
                bool on = col + row*3 == i;
                float hover = ui.Button(c, "clockPlace"+i, bx,by,48,27,() => SetClockPosition(index));
                c.Rect(bx,by,48,27,6,on ? Theme.AccentCyanSoft : Col.Mix(Theme.BgVoid,Theme.BgSurfaceHover,hover));
                c.Line(bx,by,48,27,6,1,on || hover>0 ? Theme.AccentCyan : Theme.BorderSubtle);
                c.Rect(bx+16,by+11,16,5,2,on ? Theme.AccentCyan : Theme.InkMuted);
            }
        }
        y += 146;
        c.Text(clockNotice != "" ? clockNotice : T("Оберіть циферблат. Якщо позиція зайнята, годинник стане поруч.", "Choose a face. Occupied positions snap to the nearest free space."),
            X0 + 2,y+15,13,clockNotice == "" ? Theme.InkSecondary : Theme.StatusWarn,1,0,WW);
        y += 31;
        var order = Clock.LookOrder;
        float tw = (WW - 14)/2, th = 128;
        for (int k = 0; k < order.Length; k++)
        {
            int n = order[k]; float x = X0 + k%2*(tw+14), ty = y + k/2*(th+42);
            if (ty+th+32<64 || ty>PH+4) continue;
            bool on = C.ClockLook == n;
            float hover = ui.Button(c, "ck"+n, x,ty,tw,th+31,() =>
            {
                if (C.ClockLook == n) return;
                desk.Remember("Циферблат", "Clock design");
                C.ClockLook = n; app.Save(); app.Animate(.5);
            });
            if (C.Scene == "own" && main.Scene.Tex != 0) c.Image(main.Scene.Tex,x,ty,tw,th,14,0,1,1,0);
            else Pic(C.Scene,x,ty,tw,th,14,ref made);
            c.Rect(x,ty,tw,th,14,Col.A(0xFF030611, Math.Clamp(.24f+C.Dim/120f,.24f,.78f)));
            PreviewClock(n,x+11,ty+8,tw-22,th-16,clock?.W ?? 4,clock?.H ?? 2,a,b);
            c.Line(x-1,ty-1,tw+2,th+2,15,on ? 2 : 1,on || hover>0 ? Theme.AccentCyan : Theme.BorderHairline);
            c.Text(C.En ? Clock.LookEn[n] : Clock.LookUa[n],x+3,ty+th+22,14,on ? Theme.AccentCyan : Theme.InkPrimary,2,0,tw-30);
            if (on) c.Icon(Ico.Check,x+tw-21,ty+th+8,17,Theme.AccentCyan);
        }
        return y + (order.Length+1)/2*(th+42);
    }
}
