# What the pictures for the Workshop share: the street at night, letters of light, and the mouse. Runs inside Blender. make.py starts it.
import bpy, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector

out, size, samples = sys.argv[-3], int(sys.argv[-2]), int(sys.argv[-1])
FONT = os.path.expandvars(r'%LOCALAPPDATA%\Microsoft\Windows\Fonts\Poppins-Black.ttf')
JAPANESE = r'C:\Windows\Fonts\YuGothB.ttc'
CYAN, PINK, GOLD = ('#00a2ff', '#f1fbff'), ('#ff0a6c', '#fff3f8'), ('#ffa200', '#fffaf0')
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


# Colors and light

def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c) + (1.0,)


def material(name, color, rough=0.5, metal=0.0, spec=0.5, glow=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF'].inputs
    b['Base Color'].default_value = srgb(color)
    b['Roughness'].default_value = rough
    b['Metallic'].default_value = metal
    b['Specular IOR Level'].default_value = spec
    b['Emission Color'].default_value = srgb(color)
    b['Emission Strength'].default_value = glow
    return m


def shine(name, color, power, felt=None, felt_color=None):
    """Only light, the same from every side, so that edges stay sharp. What it gives to the street can be stronger than what is seen of it."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    o, e = t.nodes.new('ShaderNodeOutputMaterial'), t.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value, e.inputs[1].default_value = srgb(color), power
    if felt is None:
        t.links.new(e.outputs[0], o.inputs[0])
        return m
    f = t.nodes.new('ShaderNodeEmission')
    f.inputs[0].default_value, f.inputs[1].default_value = srgb(felt_color or color), felt
    p, x = t.nodes.new('ShaderNodeLightPath'), t.nodes.new('ShaderNodeMixShader')
    t.links.new(p.outputs['Is Camera Ray'], x.inputs[0])
    t.links.new(f.outputs[0], x.inputs[1])
    t.links.new(e.outputs[0], x.inputs[2])
    t.links.new(x.outputs[0], o.inputs[0])
    return m


def fade(m, a, b, axis, low, high, first=0):
    """A color that goes over into another along an axis. It counts from the light that is seen, or with first=1 only for what the street gets."""
    t = m.node_tree
    place, parts, reach, ramp = (t.nodes.new('ShaderNode' + k) for k in ('NewGeometry', 'SeparateXYZ', 'MapRange', 'ValToRGB'))
    reach.inputs['From Min'].default_value, reach.inputs['From Max'].default_value = low, high
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = srgb(a), srgb(b)
    t.links.new(place.outputs['Position'], parts.inputs[0])
    t.links.new(parts.outputs[axis], reach.inputs['Value'])
    t.links.new(reach.outputs['Result'], ramp.inputs[0])
    for e in [n for n in t.nodes if n.type == 'EMISSION'][first:]: t.links.new(ramp.outputs[0], e.inputs[0])


def lamp(at, to, wide, power, color):
    """A light that is not seen itself, and not in the water either."""
    l = bpy.data.lights.new('Lamp', 'AREA')
    l.shape, l.size, l.energy, l.color = 'DISK', wide, power, srgb(color)[:3]
    o = bpy.data.objects.new('Lamp', l)
    scene.collection.objects.link(o)
    o.location = at
    o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    o.visible_glossy = False


# Shapes

def link(name, data, mat, at=(0, 0, 0)):
    o = bpy.data.objects.new(name, data)
    o.data.materials.append(mat)
    scene.collection.objects.link(o)
    o.location = at
    return o


def box(name, size_, at, mat, round_=0.0, turn=0.0, low=0.0):
    """A box that stands on its place, or lower when that is asked for."""
    x, y, z = size_[0] / 2, size_[1] / 2, size_[2]
    v = [(-x, -y, low), (x, -y, low), (x, y, low), (-x, y, low), (-x, -y, z + low), (x, -y, z + low), (x, y, z + low), (-x, y, z + low)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(v, [], [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    o = link(name, me, mat, at)
    o.rotation_euler = (0, turn, 0)
    if round_:
        b = o.modifiers.new('Bevel', 'BEVEL')
        b.width, b.segments = round_, 3
        for p in me.polygons: p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(40))
    return o


def tube(name, points, radius, mat, closed=False):
    c = bpy.data.curves.new(name, 'CURVE')
    c.dimensions = '3D'
    s = c.splines.new('POLY')
    s.points.add(len(points) - 1)
    for p, q in zip(s.points, points): p.co = (*q, 1)
    s.use_cyclic_u = closed
    c.bevel_depth, c.bevel_resolution, c.use_fill_caps = radius, 3, True
    return link(name, c, mat)


def round_(u, v, r, a=0, b=360, n=28):
    return [(u + r * math.cos(math.radians(a + (b - a) * i / n)), v + r * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + (abs(b - a) < 360))]


def rect(a, b, c, d, r=0.0):
    if not r: return [(a, b), (c, b), (c, d), (a, d)]
    return round_(c - r, d - r, r, 0, 90, 6) + round_(a + r, d - r, r, 90, 180, 6) + round_(a + r, b + r, r, 180, 270, 6) + round_(c - r, b + r, r, 270, 360, 6)


def turned(points, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(x * c - y * s, x * s + y * c) for x, y in points]


def plate(name, lines, at, mat, k=1.0):
    """A flat shape that faces the street. What lies inside another line is a hole."""
    c = bpy.data.curves.new(name, 'CURVE')
    c.dimensions, c.fill_mode, c.extrude = '2D', 'BOTH', 0.02
    for line in lines:
        s = c.splines.new('POLY')
        s.points.add(len(line) - 1)
        for p, q in zip(s.points, line): p.co = (q[0] * k, q[1] * k, 0, 1)
        s.use_cyclic_u = True
    o = link(name, c, mat, at)
    o.rotation_euler = (math.pi / 2, 0, 0)
    return o


def words(name, text, font, mat, deep=0.0, round_=0.0, spacing=1.0):
    c = bpy.data.curves.new(name, 'FONT')
    c.body, c.font = text, bpy.data.fonts.load(font, check_existing=True)
    c.extrude, c.bevel_depth, c.bevel_resolution, c.resolution_u = deep, round_, 3, 10
    c.align_x, c.space_character = 'CENTER', spacing
    return link(name, c, mat)


def extent(o):
    """Left, right, bottom and top of a text."""
    bpy.context.view_layer.update()
    x, y = [v[0] for v in o.bound_box], [v[1] for v in o.bound_box]
    return min(x), max(x), min(y), max(y)


steel = material('steel', '#15161c', 0.4, metal=0.7)


def lit(name, text, wide, color, soft, at, turn=0.0, flat=1.0, seen=True, thick=0.05, deep=0.16, spacing=1.07):
    """
    Letters with a white face, so that they can be read when the picture is small, and a tube of light around them. All the glow comes from the
    tube, so it keeps its color. Those that are not seen only show in the water. Without any depth there is no dark back.
    """
    if seen: face, edge, thick = shine(name + ' face', soft, 0.95, 1.5, color), shine(name + ' tube', color, 1.7, 6.0), thick
    else: face, edge, thick = shine(name + ' face', '#0b0710', 0.0), shine(name + ' tube', color, 3.2, 6.0), 0.062
    r = Matrix.Rotation(turn, 3, 'Y')
    k = None
    for part, mat, dp, round_, off, forward in (('back', steel, deep, 0.05, 0.045, 0.0), ('face', face, 0.02, 0.0, -0.01, deep + 0.075), ('tube', edge, 0.0, thick, 0.0, deep + 0.09)):
        if part == 'back' and not (seen and deep): continue
        o = words(name + ' ' + part, text, FONT, mat, dp, 0.0, spacing)
        if k is None:
            x0, x1, _, _ = extent(o)
            k = wide / (x1 - x0)
        o.data.size = k
        x0, x1, y0, y1 = extent(o)
        o.data.bevel_depth, o.data.offset = round_, off
        if part == 'tube': o.data.dimensions, o.data.fill_mode = '3D', 'FULL'
        o.matrix_world = Matrix.Translation(Vector(at) + r @ Vector((-(x0 + x1) / 2, -forward, -(y0 + y1) / 2 * flat))) @ r.to_4x4() \
            @ Matrix.Diagonal((1, 1, flat, 1)) @ Matrix.Rotation(math.pi / 2, 4, 'X')
        if not seen: o.visible_camera = o.visible_diffuse = o.visible_shadow = False
    return y1 - y0


# The wall and the wet street

def wall():
    m = material('bricks', '#2a2530', 0.75)
    t = m.node_tree
    n, l, b = t.nodes, t.links, t.nodes['Principled BSDF']
    at, turn, x, no, bump = (n.new('ShaderNode' + k) for k in ('TexCoord', 'Mapping', 'TexBrick', 'Invert', 'Bump'))
    turn.inputs['Rotation'].default_value = (math.pi / 2, 0, 0)
    for k, v in (('Color1', srgb('#6b4a58')), ('Color2', srgb('#46324a')), ('Mortar', srgb('#1a1620')), ('Scale', 1.0), ('Brick Width', 0.52), ('Row Height', 0.19), ('Mortar Size', 0.016)):
        x.inputs[k].default_value = v
    bump.inputs['Strength'].default_value, bump.inputs['Distance'].default_value = 0.6, 0.04
    l.new(at.outputs['Object'], turn.inputs['Vector'])
    l.new(turn.outputs['Vector'], x.inputs['Vector'])
    l.new(x.outputs['Color'], b.inputs['Base Color'])
    l.new(x.outputs['Fac'], no.inputs['Color'])
    l.new(no.outputs['Color'], bump.inputs['Height'])
    l.new(bump.outputs['Normal'], b.inputs['Normal'])
    return m


def street():
    m = material('street', '#0b0d12', 0.3, spec=0.8)
    t = m.node_tree
    n, l, b = t.nodes, t.links, t.nodes['Principled BSDF']
    at, pools, ramp, grain, times, bump = (n.new('ShaderNode' + k) for k in ('TexCoord', 'TexNoise', 'ValToRGB', 'TexNoise', 'Math', 'Bump'))
    pools.inputs['Scale'].default_value, pools.inputs['Detail'].default_value = 0.55, 3
    grain.inputs['Scale'].default_value, grain.inputs['Detail'].default_value = 42, 4
    for e, p, v in zip(ramp.color_ramp.elements, (0.42, 0.62), (0.12, 0.36)): e.position, e.color = p, (v, v, v, 1)
    times.operation = 'MULTIPLY'
    bump.inputs['Strength'].default_value, bump.inputs['Distance'].default_value = 0.5, 0.03
    l.new(at.outputs['Object'], pools.inputs['Vector'])
    l.new(at.outputs['Object'], grain.inputs['Vector'])
    l.new(pools.outputs['Fac'], ramp.inputs['Fac'])
    l.new(ramp.outputs['Color'], b.inputs['Roughness'])
    l.new(grain.outputs['Fac'], times.inputs[0])
    l.new(ramp.outputs['Color'], times.inputs[1])
    l.new(times.outputs['Value'], bump.inputs['Height'])
    l.new(bump.outputs['Normal'], b.inputs['Normal'])
    return m


box('Wall', (30, 0.4, 12), (0, 0.2, 0), wall())
box('Street', (40, 30, 0.1), (0, -15, -0.1), street())
box('Pavement', (40, 1.5, 0.14), (0, -0.75, 0), material('pavement', '#4a4652'), 0.03)


def mouse(at):
    """The mouse, with its tip at a place."""
    for mat, grow, forward in ((shine('mouse', '#ffffff', 1.0), 0.0, 0.9), (shine('mouse edge', '#0a0a12', 1.0), 0.09, 0.78)):
        c = bpy.data.curves.new('Mouse', 'CURVE')
        c.dimensions, c.fill_mode, c.extrude, c.offset = '2D', 'BOTH', 0.05, grow
        s = c.splines.new('POLY')
        shape = ((0, 0), (0, -16.2), (3.75, -12.75), (6.35, -18.7), (9.05, -17.5), (6.5, -11.75), (11.6, -11.55))
        s.points.add(len(shape) - 1)
        for p, q in zip(s.points, shape): p.co = (q[0] * 0.088, q[1] * 0.088, 0, 1)
        s.use_cyclic_u = True
        link('Mouse', c, mat, Vector(at) + Vector((0.04, -forward, -0.02))).rotation_euler = (math.pi / 2, 0, 0)


def draw(not_in_water=()):
    """The light in the street and the camera, and then the picture. What the names begin with that are given does not show in the water."""
    for o in bpy.data.objects:
        if o.name.startswith(tuple(not_in_water)): o.visible_glossy = False
    lamp((0, -10, 12), (0, 0, 3), 12, 420, '#4a55ff')
    lamp((-9, -6, 4), (-2, 0, 4), 3, 260, '#ff3d9a')
    lamp((9, -6, 5), (2, 0, 4), 3, 260, '#19b8ff')
    scene.world = bpy.data.worlds.new('World')
    scene.world.use_nodes = True
    sky = scene.world.node_tree.nodes['Background'].inputs
    sky[0].default_value, sky[1].default_value = srgb('#1a1640'), 0.55
    camera = bpy.data.cameras.new('Camera')
    camera.lens = 54
    scene.camera = bpy.data.objects.new('Camera', camera)
    scene.collection.objects.link(scene.camera)
    eye = Vector((0.0, -16.5, 2.5))
    scene.camera.location = eye
    scene.camera.rotation_euler = (Vector((0.0, 0.0, 2.86)) - eye).to_track_quat('-Z', 'Y').to_euler()

    take(out)


def take(to):
    """Draws it on the processor, and leaves the light as plain numbers for make.py."""
    r, y = scene.render, scene.cycles
    r.engine, y.device = 'CYCLES', 'CPU'
    r.resolution_x = r.resolution_y = size
    r.threads_mode, r.threads = 'FIXED', max(1, (os.cpu_count() or 2) // 2)
    y.samples, y.use_adaptive_sampling, y.adaptive_threshold = samples, True, 0.02
    y.use_denoising, y.denoiser = True, 'OPENIMAGEDENOISE'
    y.max_bounces, y.sample_clamp_indirect, y.caustics_reflective, y.caustics_refractive = 8, 8, False, False
    scene.view_settings.view_transform = 'Standard'
    r.image_settings.file_format, r.image_settings.color_depth = 'OPEN_EXR', '32'
    r.filepath = to + '.exr'
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(to + '.exr')
    im.colorspace_settings.name = 'Non-Color'
    a = np.empty(size * size * im.channels, np.float32)
    im.pixels.foreach_get(a)
    np.save(to + '.npy', a.reshape(size, size, -1)[::-1, :, :3])
    print('KIT done')
