"""Write editable RGBA Aseprite/LibreSprite timelines without asset import side effects."""
import struct
import zlib


def chunk(kind, data):
    return struct.pack('<IH', 6 + len(data), kind) + data


def string(value):
    encoded = value.encode('utf8')
    return struct.pack('<H', len(encoded)) + encoded


def write_ase(path, frames, tags, layer_names, width, height):
    # Aseprite file-format v1, RGBA compressed cels; LibreSprite-native timeline.
    blocks = []
    for frame_index, (layers, milliseconds) in enumerate(frames):
        chunks = []
        if frame_index == 0:
            for name in layer_names:
                chunks.append(chunk(0x2004, struct.pack('<HHHHHHB', 3, 0, 0, width, height, 0, 255) + b'\0' * 3 + string(name)))
            data = struct.pack('<H', len(tags)) + b'\0' * 8
            for name, start, end in tags:
                data += struct.pack('<HHB', start, end, 0) + b'\0' * 8 + bytes((201, 168, 106, 0)) + string(name)
            chunks.append(chunk(0x2018, data))
        for layer_index, name in enumerate(layer_names):
            image = layers.get(name)
            if image is None or image.getbbox() is None:
                continue
            x, y, x2, y2 = image.getbbox()
            image = image.crop((x, y, x2, y2))
            cel = struct.pack('<HhhBH', layer_index, x, y, 255, 2) + b'\0' * 7 + struct.pack('<HH', image.width, image.height) + zlib.compress(image.tobytes(), 9)
            chunks.append(chunk(0x2005, cel))
        data = b''.join(chunks)
        blocks.append(struct.pack('<IHHH', 16 + len(data), 0xF1FA, len(chunks), milliseconds) + b'\0' * 2 + struct.pack('<I', 0) + data)
    header = bytearray(128)
    struct.pack_into('<IHHHHHIH', header, 0, 128 + sum(map(len, blocks)), 0xA5E0, len(frames), width, height, 32, 1, 100)
    header[34] = 1
    header[35] = 1
    path.write_bytes(bytes(header) + b''.join(blocks))
