"""Serve the built game through Vite preview for a browser tool."""
import atexit
import os
from functools import cache
from pathlib import Path
import selectors
import shutil
import subprocess

ROOT = Path(__file__).resolve().parents[1]


@cache
def game_url():
    if not (ROOT / "dist/index.html").is_file():
        raise RuntimeError("Build the game first with npm run build")
    script = """
        import { preview } from "vite";
        const server = await preview({preview: {host: "127.0.0.1", port: 0, strictPort: true}});
        const {port} = server.httpServer.address();
        console.log("LC_PREVIEW=" + port);
    """
    proc = subprocess.Popen(
        ["node", "--input-type=module", "-e", script],
        cwd=ROOT, stdout=subprocess.PIPE, text=True,
    )
    atexit.register(proc.terminate)
    with selectors.DefaultSelector() as selector:
        selector.register(proc.stdout, selectors.EVENT_READ)
        if selector.select(30):
            line = proc.stdout.readline().strip()
            if line.startswith("LC_PREVIEW="):
                base = os.environ.get("LC_SITE_BASE", "/").strip("/")
                return f"http://127.0.0.1:{line.split('=', 1)[1]}/{base}".rstrip("/") + "/"
    raise RuntimeError("Vite preview failed to start")


def chrome_path():
    return os.environ.get("LC_CHROME") or shutil.which("google-chrome") or shutil.which("chromium")


def atlas_option(page, pixi):
    page.add_init_script(
        f"localStorage.setItem('vic.opt', JSON.stringify({{pixiAtlas: {int(pixi)}}}))"
    )


def verify_atlas(page, pixi):
    if pixi:
        page.wait_for_function(
            "window.LC_PIXIMAP?.isActive() && !!document.querySelector('#map.has-pixi canvas')"
        )
