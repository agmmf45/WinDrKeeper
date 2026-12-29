"""Pictures for the README, from tools/shots (run shots.ps1 first): python tools/pictures.py. Needs Chrome."""
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

here = Path(__file__).resolve().parent
chrome = r'C:\Program Files\Google\Chrome\Application\chrome.exe'


def shoot(job):
    number, name = job
    to = here.parent / 'images' / f'{number}-{name}.png'
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
        subprocess.run([chrome, '--headless=new', '--hide-scrollbars', '--force-device-scale-factor=2', '--window-size=1600,900', f'--user-data-dir={profile}',
                        '--allow-file-access-from-files', '--virtual-time-budget=3000', f'--screenshot={to}', (here / 'pictures.html').as_uri() + '#' + name],
                       check=True, capture_output=True, timeout=50)
    return to.name


with ThreadPoolExecutor(3) as pool:
    print(*pool.map(shoot, enumerate(('cover', 'buttons', 'camera', 'settings', 'setup'), 1)))
