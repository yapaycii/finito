"""Programı Windows'un kendi derleyicisiyle derler; ek kurulum gerekmez. Ad ve sürüm kimlik.txt'den gelir. İngilizce paketin programı en/ klasörüne çıkar.

Çalıştırma:  python paketleme/derle.py [en]

<Ad>.g.resources: yazı tipi. Adı exe'nin adıyla aynı olmalı, WPF öyle arar."""
import os, subprocess, sys
from pathlib import Path

UYG = Path(__file__).resolve().parents[1]
K = dict(s.split('=', 1) for s in (UYG / 'kimlik.txt').read_text('utf-8').splitlines() if '=' in s and not s.startswith('#'))
EXE, EXE_EN = UYG / (K['dosya'] + '.exe'), UYG / 'en' / (K['dosya'] + '.exe')

def derle(en=False):
    exe = EXE_EN if en else EXE; exe.parent.mkdir(exist_ok=True)
    t = lambda s: '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'
    (UYG / 'uygulama/Kimlik.cs').write_text(f'''// paketleme/derle.py yazar; elle değiştirme. Ad ve sürüm kimlik.txt'de.
using System.Reflection;
[assembly: AssemblyTitle({t(K['ad'])})] [assembly: AssemblyProduct({t(K['ad'])})] [assembly: AssemblyVersion({t(K['surum'] + '.0')})] [assembly: AssemblyFileVersion({t(K['surum'] + '.0')})]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
static class Kimlik {{ public const string Ad = {t(K['ad'])}, Surum = {t(K['surum'])}, Dosya = {t(K['dosya'])}, Dil = "{'en' if en else 'tr'}", Paket = {t(K['dosya'] + ('-English' if en else '') + '.zip')}; public static readonly string[] Eski = {{ {', '.join(t(x.strip()) for x in K['eski'].split(',') if x.strip())} }}; }}
''', 'utf-8-sig')
    F = Path(os.environ['WINDIR']) / 'Microsoft.NET/Framework64/v4.0.30319'
    return subprocess.run([str(F / 'csc.exe'), '/nologo', '/codepage:65001', '/utf8output', '/target:winexe', '/platform:x64', '/optimize+', '/win32icon:simge.ico', '/win32manifest:Manifest.xml', f'/out:{exe}', f'/lib:{F / "WPF"}',
        *('/r:' + r + '.dll' for r in ('System.Windows.Forms', 'System.Drawing', 'System.IO.Compression', 'System.Core', 'Microsoft.CSharp', 'PresentationFramework', 'PresentationCore', 'WindowsBase', 'WindowsFormsIntegration', 'UIAutomationProvider', 'UIAutomationTypes', 'System.Web.Extensions')), f'/r:{F / "System.Xaml.dll"}',
        *(f'/resource:{r},{r}' for r in ('cizim.zip', 'vur.wav', 'ayar.xaml', 'Tema.xaml', 'simge.ico')), f'/resource:font/yazi.resources,{EXE.stem}.g.resources', '*.cs'], cwd=UYG / 'uygulama').returncode == 0

if __name__ == '__main__': sys.exit(0 if derle('en' in sys.argv) else 'Derlenemedi')
