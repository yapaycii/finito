# Finito

Claude Code çalışırken ekranın köşesinde küçük bir şey durur: çay bardağı, roket ya da kendi resmin. İş uzadıkça dolar, bitince masaya vurur, Claude soru sorunca "?" çıkar. Windows için, İngilizce ve Türkçe.

*A little something in the corner of your screen that fills up while Claude Code works. [English below](#finito-english).*

![Finito](simge.png)

Bağımsız bir programdır, Anthropic'in ürünü değildir.

## İndir

1. **[Finito.zip dosyasını indir](https://github.com/yapaycii/finito/releases/latest/download/Finito.zip)**.
2. İnen zip'e sağ tıkla, **Tümünü ayıkla**'yı seç ve klasörü kalacağı yere koy.
3. **Finito** dosyasına çift tıkla, köşende duracak şeyi seç. Başka bir şey kurmak gerekmez; Başlat menüsüne ve masaüstüne kısayolunu kendisi ekler.

Bu paket baştan sona Türkçedir. İngilizce paket ayrı dosyadır: [Finito-English.zip](https://github.com/yapaycii/finito/releases/latest/download/Finito-English.zip). Dil Ayarlar'dan da değişir; güncelleme dilini ve ayarlarını değiştirmez.

Windows "bilgisayarınız korundu" derse **Ek bilgi**'ye, sonra **Yine de çalıştır**'a tıkla; dosya imzasız olduğu için bu uyarı çıkabilir. Claude Code gerekir (terminal ya da masaüstü uygulamasının Code sekmesi); claude.ai sohbetini görmez.

## Ne okur, nereye bağlanır

- Claude Code her açık oturum için `~/.claude/sessions/<süreç>.json` dosyasına durumunu yazar. Finito saniyede bir yalnız dört alanı kullanır: `pid`, `procStart`, `status`, `statusUpdatedAt`. Sohbetlerini okumaz, hiçbir Claude ayarını değiştirmez.
- İnternete yalnız güncelleme için çıkar: günde bir GitHub'a son sürümün numarasını sorar, kullanım bilgisi göndermez. Ayarlar'daki **Yeni sürüme bak** kapalıysa hiç bağlanmaz.
- Ayarların, eklediğin resimler ve ses yalnız programın klasöründe durur.

Bu dosya Claude Code'un iç biçimidir. Bir gün değişirse Finito bunu kendi penceresinde söyler.

## Güncelleme ve kaldırma

Yeni sürüm çıkınca pencerenin üstünde yeşil **Güncelle** düğmesi belirir; ayarların kalır. Kaldırmak için Ayarlar'da **Uygulamayı kaldır**'a bas, sonra klasörü sil. Eklediğin resimleri silmeden önce sorar.

## Geliştirme

Windows'un kendi derleyicisi yeter: `python paketleme/derle.py`. Testler: `Finito.exe --test --ayar=<boş klasör>` (sonuç `test.txt`). Açık programın yanında deneme: `--ad=Deneme --ayar=<klasör> --oturumlar=<klasör>`. İki paket (Türkçe ve İngilizce): `python paketleme/paketle.py`; ikisi de aynı sürüme eklenir. Ad, logo ve sürüm yalnız [kimlik.txt](kimlik.txt) içinde. Yeni hazır şekil: [cizim/bardaklar/KAYNAK.md](cizim/bardaklar/KAYNAK.md).

## Açık kaynak

Kod [MIT lisanslı](LICENSE): indirip kendi bilgisayarında değiştirebilir, kendi sürümünü paylaşabilirsin. Bu depoya yalnız Yapaycı yazar; kendi sürümün için **Fork**'a bas.

Bardak çizimleri kamu malı (CC0), kaynakları [KAYNAK.md](cizim/bardaklar/KAYNAK.md) içinde. Kum saati, roket, pil ve logo bu proje için çizildi, vurma sesi hesapla üretildi. Yazı tipi Gabarito, [SIL OFL](uygulama/font/OFL.txt); dişli simgesi Lucide, [ISC](uygulama/LICENSE-Lucide.txt).

---

# Finito (English)

A little something sits in the corner of your screen while Claude Code works: a glass of tea, a rocket or your own picture. It fills up as the job goes on, taps the table when it's done, and shows a "?" when Claude is waiting for you.

**[Download Finito-English.zip](https://github.com/yapaycii/finito/releases/latest/download/Finito-English.zip)**, extract it to where it will stay, then double-click **Finito**. For Windows; needs Claude Code (terminal, or the Code tab in the desktop app). It adds its own Start menu and desktop shortcuts once. If Windows says it protected your PC, choose **More info**, then **Run anyway**; the file isn't signed.

It reads only whether Claude Code is working, waiting or idle, from Claude Code's own status files. It never reads your chats and never changes Claude's settings. Once a day it asks GitHub for the latest version number and sends nothing about you; you can turn that off in Settings. To remove it, use **Settings > Uninstall the app**, then delete the folder.

An independent app, not made or endorsed by Anthropic. Open source under the [MIT license](LICENSE); only Yapaycı writes to this repository, so use **Fork** for your copy. The glass drawings are public domain (CC0), the Gabarito font is under the SIL OFL and the gear icon is from Lucide (ISC).
