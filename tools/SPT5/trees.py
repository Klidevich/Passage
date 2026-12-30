"""Regenerate the SDK class layouts for the client that reads local scene data."""
from pathlib import Path
import sys
import re
import subprocess
import tempfile

def generate(sdk, dest):
    template = Path(sdk)/'Tools/GameTypeTrees/dump_typetrees.py'
    text = template.read_text(encoding="utf-8-sig")
    if text.count('VERSION = "2022.3.43f1"') != 1 or text.count('out = os.path.join(') != 1:
        raise ValueError("Expected the SDK 1.9.3 tree generator")
    text = text.replace('VERSION = "2022.3.43f1"', 'VERSION = "6000.5.7f1"')
    out = Path(dest).resolve()/'TarkovGameTypeTrees.cs'
    text = re.sub(r'^out = os.path.join\(.*\)$',lambda _: 'out = '+repr(str(out)),text,flags=re.M)
    with tempfile.TemporaryDirectory() as work:
        script = Path(work)/'dump.py'
        script.write_text(text,encoding="utf-8")
        subprocess.run([sys.executable,'-B','-X','utf8',str(script)],check=True)
    if '6000.5.7f1' not in out.read_text(encoding="utf-8"):
        raise ValueError("Wrong Unity type tree version")

if __name__ == '__main__':
    generate(*sys.argv[1:])
