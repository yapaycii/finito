// Köşedekinin hareketi: iş sürerken durur, iş bitince kalkıp masaya vurur, Claude sorunca usulca sallanır. Zamanı dışarıdan alır; ekran ve ses bilmez.
using System;

class Resim {   // ekrana konacak anın tarifi
    public double Sure, An; public float Kalk, Aci, Kay, Vurus = -1, Dolu; public bool Soru, Buhar;   // Vurus: vurduktan sonra 0-1 arası
    public bool Duruyor { get { return !Buhar && Kalk == 0 && Aci == 0 && Kay == 0 && (Vurus < 0 || Vurus >= 1); } }
}

class Akis {
    enum E { Yok, Dur, Vur, Bekle }
    E e; double bas, saydam, cay, soruBas = -1; bool vuruldu, sesli, uzakKaldi, bitti;
    public bool Vurdu;       // bu adımda ses çalınacak; okuyan sıfırlar
    public float Saydam { get { return (float)saydam; } }
    public bool Gorunur { get { return saydam > 0; } }
    public bool Mesgul { get { return e > E.Dur; } }
    public void Buyur(double an, double sure, bool ses = true) { e = E.Vur; bas = an; saydam = 1; cay = sure; vuruldu = false; sesli = ses; bitti = true; }
    static double Yumusak(double v) { v = Math.Max(0, Math.Min(1, v)); return v * v * (3 - 2 * v); }

    // sure: süren en uzun iş (yoksa 0). uzakta: bilgisayarın başında kimse yok, biten çay masada bekler.
    public Resim Adim(double an, double dt, double sure, bool goster, bool soru, bool uzakta) {
        var r = new Resim { An = an, Dolu = bitti ? 1 : 0 }; double t = an - bas;
        if (!soru) soruBas = -1; else if (soruBas < 0) soruBas = an;
        if (e == E.Vur) {
            double k = t * 24, v = Math.Max(0, Math.Min(1, (k - 11) / 3)), h = Yumusak(k / 7) * (1 - v * v); r.Dolu = (float)Yumusak(k / 7); r.Kalk = (float)h; r.Aci = (float)(h * -7);
            if (k >= 14) { if (!vuruldu) { vuruldu = true; Vurdu = sesli; } if (k < 22) { r.Kay = (float)(Math.Sin(k * 2.6) * (22 - k) / 8); r.Aci = -r.Kay * 2; } r.Vurus = (float)((k - 14) / 11); }
            if (k >= 26) { e = E.Bekle; bas = an; uzakKaldi = false; }
        } else if (e == E.Bekle) {
            if (uzakta) uzakKaldi = true; else if (uzakKaldi) Buyur(an, cay, false); else if (t > 1.5) e = E.Dur;   // dönünce bir kez daha, sessizce
        }
        if (e <= E.Dur) {
            bool var_ = soru || sure > 0 && goster; if (var_) { e = E.Dur; if (bitti) { bitti = false; r.Dolu = 0; } } if (sure > 0) cay = sure; saydam = Math.Max(0, Math.Min(1, saydam + (var_ ? dt : -dt) * 3)); if (saydam <= 0) e = E.Yok;
            if (soru) { double s = an - soruBas, p = s % 3 / .7; r.Soru = true; if (s < 12 && p < 1) r.Aci = (float)(Math.Sin(p * Math.PI * 4) * 6 * (1 - p)); }
            else r.Buhar = var_;
        }
        r.Sure = cay; return r;
    }
}

static class Soz {
    public static readonly string Sistem = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en"; public static bool Tr;
    public static string S(string tr, string en) { return Tr ? tr : en; }
    public static string Sure(double sn) {
        int s = (int)sn, dk = s / 60, sa = dk / 60;
        return s < 60 ? s + S(" sn", " s") : sa == 0 ? dk + S(" dk", " min") : sa + S(" sa", " h") + (dk % 60 > 0 ? " " + dk % 60 + S(" dk", " min") : "");
    }
}
