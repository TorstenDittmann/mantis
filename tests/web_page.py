"""Open exported Mantis pages in Chromium with WebGPU and read their frames back."""
import base64
import io
import os
import time
from urllib.parse import urlsplit

# Chromium's WebGPU falls back to SwiftShader on machines without a GPU. Without a Vulkan compositor, headless
# Chromium loses the device as soon as a page configures a WebGPU canvas.
BROWSER_ARGS = ['--enable-unsafe-webgpu', '--enable-unsafe-swiftshader', '--use-webgpu-adapter=swiftshader',
                '--enable-features=Vulkan', '--use-angle=vulkan']


def launch(playwright, args=()):
    """Start Chromium with WebGPU, or the browser in CHROMIUM_PATH."""
    return playwright.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),
                                      args=[*BROWSER_ARGS, *args])


def capture(url):
    """Ask the page to keep its frames readable. Headless browsers cannot read a WebGPU canvas."""
    link = urlsplit(url)
    return link._replace(query=link.query + ('&' if link.query else '') + 'capture=1').geturl()


def frame_png(page):
    """The last frame a capture=1 page drew, as PNG bytes."""
    return base64.b64decode(page.evaluate('window.mantisRenderer.png()'))


def frame(page):
    """The last frame a capture=1 page drew, as an RGB Pillow image."""
    from PIL import Image
    return Image.open(io.BytesIO(frame_png(page))).convert('RGB')


def errors(page):
    """Collect uncaught page errors and WebGPU validation messages, which gpu.js logs as console errors."""
    found = []
    page.on('pageerror', lambda error: found.append(str(error)))
    page.on('console', lambda message: message.type == 'error' and message.text.startswith('WebGPU:')
            and found.append(message.text))
    return found


def frame_after(page, action, timeout=180):
    """Run action, such as a key press, then wait until a capture=1 page has drawn after it and return that frame
    as PNG bytes. State changes apply when the event is handled, so any frame drawn later shows them."""
    before = page.evaluate('window.mantisRenderer.frames')
    action()
    page.wait_for_function(f'window.mantisRenderer.frames > {before} && !window.mantisRenderer.busy',
                           timeout=timeout * 1000)
    return frame_png(page)
