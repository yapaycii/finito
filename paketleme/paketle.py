"""Derler, programın kendi testini koşar, paylaşılacak iki zip'i yazar. Ad kimlik.txt'den gelir.

Çalıştırma:  python paketleme/paketle.py
Çıktı: uygulamalar/_paketler/<dosya>.zip (Türkçe) ve <dosya>-English.zip (içlerinde tek klasör: "<ad>/"). İkisi de aynı GitHub sürümüne eklenir.
"""
import subprocess, sys, tempfile, zipfile
from pathlib import Path
from derle import EXE, EXE_EN, K, UYG, derle

metin = lambda ad: b'\xef\xbb\xbf' + (UYG / ad).read_text('utf-8-sig').replace('{AD}', K['ad'].upper()).replace('{ad}', K['ad']).replace('\n', '\r\n').encode('utf-8')   # eski Not Defteri de Türkçe harfleri doğru açsın
for en, exe, ek, oku, okuad, lisans in ((True, EXE_EN, '-English', 'paketleme/en/README.txt', 'README.txt', 'LICENSE'), (False, EXE, '', 'BENIOKU.txt', 'BENIOKU.txt', 'LISANS')):   # Türkçesi sonda: Kimlik.cs öyle kalsın
    if not derle(en): sys.exit('Derlenemedi')
    with tempfile.TemporaryDirectory() as t:
        if subprocess.run([str(exe), '--test', '--dil=tr', f'--ayar={t}']).returncode: sys.exit((Path(t) / 'test.txt').read_text('utf-8'))
        print((Path(t) / 'test.txt').read_text('utf-8').splitlines()[-1])
    hedef = UYG.parent / '_paketler' / (K['dosya'] + ek + '.zip'); hedef.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(hedef, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for ad, veri in ((K['ad'] + '.exe', exe.read_bytes()), (okuad, metin(oku)), (lisans + '.txt', metin('LICENSE')), (lisans + '-Gabarito.txt', metin('uygulama/font/OFL.txt')), (lisans + '-Lucide.txt', metin('uygulama/LICENSE-Lucide.txt'))): z.writestr(zipfile.ZipInfo(K['ad'] + '/' + ad, (2026, 12, 30, 12, 0, 0)), veri, zipfile.ZIP_DEFLATED)
    print(hedef, hedef.stat().st_size // 1024, 'KB')
