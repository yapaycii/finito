# Hazır şekiller

Kum saati, roket ve pil (`cizim/sekiller/`) bu proje için çizildi, dış kaynak yok.

Bardakların üçü de CC0 1.0 (kamu malı): programla dağıtılabilir, değiştirilebilir, ad yazmak gerekmez. Lisans 2026-12-29'da çizimin kendi sayfasından okundu.

| Dosya | Kaynak | Çizen |
| --- | --- | --- |
| incebelli.svg | https://openclipart.org/detail/353013/turkish-tea | j4p4n |
| cikartma.svg | https://openclipart.org/detail/352996/turkish-tea (Wikimedia'daki kamu malı bir çizimden, Kurmanbek) | j4p4n |
| cam.png | https://freesvg.org/vector-of-a-turkish-tea | OpenClipart / FreeSVG |

İnce bellide kaşık çıkarıldı, çizgi kalınlaştırıldı.

## Yeni şekil eklemek

- Tek resim: SVG'yi `cizim/sekiller/` içine koy, `cizim/bardaklar.cjs` içindeki `TEK` listesine ekle. Program alttan yukarı doldurur.
- Bardak: dosyayı buraya koy, kaynağını ve lisansını yukarıya yaz, `L` listesine ekle: hangi parça sıvı, hangisi arkada.

Sonra `node cizim/bardaklar.cjs` ve `python paketleme/derle.py`. Ayar ekranı yenisini kendisi gösterir.
