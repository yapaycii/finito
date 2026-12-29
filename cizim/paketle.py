"""cizim/kareler içindekileri tek dosyada toplar: uygulama/cizim.zip (PNG zaten sıkışık, o yüzden yalnız saklanır)."""
import zipfile
from pathlib import Path
K = Path(__file__).resolve().parent
with zipfile.ZipFile(K.parent / 'uygulama/cizim.zip', 'w', zipfile.ZIP_STORED) as z:
    for f in sorted((K / 'kareler').iterdir()): z.writestr(zipfile.ZipInfo(f.name, (2026, 1, 1, 0, 0, 0)), f.read_bytes())
print((K.parent / 'uygulama/cizim.zip').stat().st_size // 1024, 'KB')
