"""Derler, programın kendi testini koşar, paylaşılacak zip'i yazar. Ad kimlik.txt'den gelir.

Çalıştırma:  python paketleme/paketle.py
Çıktı: uygulamalar/_paketler/<dosya>.zip (içinde tek klasör: "<ad>/")
"""
import subprocess, sys, tempfile, zipfile
from pathlib import Path
from derle import EXE, K, UYG, derle

HEDEF = UYG.parent / '_paketler' / (K['dosya'] + '.zip')
if not derle(): sys.exit('Derlenemedi')
with tempfile.TemporaryDirectory() as t:
    if subprocess.run([str(EXE), '--test', '--dil=tr', f'--ayar={t}']).returncode: sys.exit((Path(t) / 'test.txt').read_text('utf-8'))
HEDEF.parent.mkdir(exist_ok=True)
metin = lambda ad: b'\xef\xbb\xbf' + (UYG / ad).read_text('utf-8-sig').replace('{AD}', K['ad'].upper()).replace('{ad}', K['ad']).replace('\n', '\r\n').encode('utf-8')   # eski Not Defteri de Türkçe harfleri doğru açsın
with zipfile.ZipFile(HEDEF, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for ad, veri in ((K['ad'] + '.exe', EXE.read_bytes()), ('BENIOKU.txt', metin('BENIOKU.txt')), ('LICENSE.txt', metin('LICENSE')), ('LICENSE-Gabarito.txt', metin('uygulama/font/OFL.txt')), ('LICENSE-Lucide.txt', metin('uygulama/LICENSE-Lucide.txt'))): z.writestr(zipfile.ZipInfo(K['ad'] + '/' + ad, (2026, 12, 29, 12, 0, 0)), veri, zipfile.ZIP_DEFLATED)
print(HEDEF, HEDEF.stat().st_size // 1024, 'KB')
