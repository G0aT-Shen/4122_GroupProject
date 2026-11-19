from pathlib import Path
import subprocess
root=Path.cwd();ffmpeg=root/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
dest=root/'Assets/_Project/Resources/MovementFerry/Movies';prod=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09'
for path in sorted(dest.glob('*.mp4')):
    encoded=root/'Temp/CSharpConsole/AgentScratch'/('encoded-'+path.name)
    subprocess.run([str(ffmpeg),'-hide_banner','-loglevel','error','-y','-i',str(path),'-an','-c:v','libx264','-crf','17','-preset','fast','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-movflags','+faststart',str(encoded)],check=True)
    path.write_bytes(encoded.read_bytes())
    print(path.name, path.stat().st_size)
