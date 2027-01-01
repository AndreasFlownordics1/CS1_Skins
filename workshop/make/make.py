# Makes the picture for the Workshop. Needs Blender, numpy and Pillow, and the font Poppins. One takes about two minutes:
#   python workshop/make/make.py                 Skins, in workshop/PreviewImage.png
#   python workshop/make/make.py -draft          a quick one in bin/workshop, with the small sizes beside it
#   python workshop/make/make.py -again          only puts the glow on anew
# Steam takes no picture of 1 MB or more, and shows it 200 pixels wide on the page where people choose.
import glob, os, subprocess, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', 'PreviewImage.png')
WORK = os.path.join(HERE, '..', '..', 'bin', 'workshop')
DRAWN, SIZE, SAMPLES, MOST = 1536, 1024, 200, 1000000
DRAFT = '-draft' in sys.argv
NAME = os.path.join(WORK, 'skins' + ('_draft' if DRAFT else ''))


def draw():
    """Blender draws the street with the lowest priority, so that whatever else the computer does goes first."""
    os.makedirs(WORK, exist_ok=True)
    blender = sorted(glob.glob(os.path.expandvars(r'%LOCALAPPDATA%\Programs\Blender\*\blender.exe')) + glob.glob(os.path.expandvars(r'%ProgramFiles%\Blender Foundation\*\blender.exe')))
    if not blender: sys.exit('Blender is not on this computer.')
    with open(NAME + '.log', 'w', encoding='utf-8') as log:
        code = subprocess.call([blender[-1], '-b', '--factory-startup', '--python-exit-code', '1', '--python', os.path.join(HERE, 'skins.py'), '--', NAME, str(768 if DRAFT else DRAWN), str(90 if DRAFT else SAMPLES)],
                               stdout=log, stderr=log, creationflags=subprocess.IDLE_PRIORITY_CLASS)
    if code: sys.exit('Blender did not get through. See ' + NAME + '.log')
    return np.load(NAME + '.npy')


def blur(x, r):
    n = x.shape[0]
    f = np.fft.rfft2(np.pad(x, n // 2, mode='edge'))
    y, z = np.fft.fftfreq(2 * n)[:, None], np.fft.rfftfreq(2 * n)[None, :]
    return np.clip(np.fft.irfft2(f * np.exp(-2 * (np.pi * r) ** 2 * (y * y + z * z)), s=(2 * n, 2 * n))[n // 2:n // 2 + n, n // 2:n // 2 + n], 0, None)


def glow(a, much=3.0, above=1.05):
    """Light around what is very bright. It lies on the bricks. On the letters it would only take the edge off them."""
    n = a.shape[0]
    top = a.max(axis=2, keepdims=True)
    over = a * np.clip((top - above) / np.maximum(top, 1e-6), 0, 1)
    g = sum(w * np.stack([blur(over[..., c], s * n) for c in range(3)], 2) for s, w in ((0.004, 0.40), (0.012, 0.30), (0.035, 0.18), (0.09, 0.12)))
    k = np.clip((top - 0.35) / 0.5, 0, 1)
    return a + g * much * (1 - 0.72 * k * k * (3 - 2 * k))


def curve(a, power=1.15, knee=0.8, white=2.6):
    """Keeps the colors, and only bends what is too bright. What is far too bright goes towards white."""
    a = a * power
    top = a.max(axis=2, keepdims=True)
    k = np.where(top > knee, knee + (1 - knee) * (1 - np.exp(-(top - knee) / (1 - knee))), top)
    w = np.clip((top - white) / 5.0, 0, 1) ** 0.8
    return a * k / np.maximum(top, 1e-6) * (1 - w) + k * w


def finish(a, strong=1.1, dark=0.18):
    """The numbers of a screen, colors a little stronger, and corners a little darker."""
    a = np.where(a <= 0.0031308, a * 12.92, 1.055 * np.power(np.clip(a, 1e-9, None), 1 / 2.4) - 0.055)
    grey = (a @ np.array([0.2126, 0.7152, 0.0722]))[..., None]
    a = grey + (a - grey) * strong
    y, x = np.mgrid[0:a.shape[0], 0:a.shape[0]] / (a.shape[0] - 1) * 2 - 1
    a = a * (1 - dark * np.clip((x * x + y * y - 0.7) / 1.3, 0, 1) ** 1.2)[..., None]
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))


def beside(im):
    """The picture, and beside it as small as the Workshop shows it."""
    s = Image.new('RGB', (im.width + 230, im.height), '#1b2838')
    s.paste(im, (0, 0))
    y = 10
    for n in (200, 120, 64):
        s.paste(im.resize((n, n), Image.LANCZOS), (im.width + 15, y))
        y += n + 15
    return s


light = np.load(NAME + '.npy') if '-again' in sys.argv else draw()
large = finish(curve(glow(np.clip(light.astype(np.float64), 0, None))))
if DRAFT:
    beside(large).save(NAME + '.png')
    sys.exit()
large.save(NAME + '.png')
size, to = SIZE, OUT
os.makedirs(os.path.dirname(to), exist_ok=True)
while True:
    large.resize((size, size), Image.LANCZOS).save(to, optimize=True)
    if os.path.getsize(to) < MOST: break
    size -= 32
print('%s: %d x %d, %d bytes' % (os.path.relpath(to, os.path.join(HERE, '..', '..')), size, size, os.path.getsize(to)))
