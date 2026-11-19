from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import re

ROOT=Path('E:/4122Game/4122_GroupProject/docs/evidence/current/local-map-sequences-2026-11-09')
class ReviewHandler(SimpleHTTPRequestHandler):
    def __init__(self,*args,**kwargs):
        super().__init__(*args,directory=str(ROOT),**kwargs)
    def send_head(self):
        path=Path(self.translate_path(self.path)).resolve()
        if not path.is_relative_to(ROOT.resolve()):
            self.send_error(403);return None
        self.byte_range=None
        if path.is_file():
            stream=path.open('rb');size=path.stat().st_size
            request=self.headers.get('Range')
            match=re.fullmatch(r'bytes=(\d*)-(\d*)',request or '')
            if match:
                start=int(match[1]) if match[1] else max(0,size-int(match[2] or size))
                end=min(size-1,int(match[2])) if match[1] and match[2] else size-1
                if start>=size or end<start:
                    stream.close();self.send_error(416);return None
                self.byte_range=(start,end);stream.seek(start)
                self.send_response(206);self.send_header('Content-Range',f'bytes {start}-{end}/{size}')
                length=end-start+1
            else:
                self.send_response(200);length=size
            self.send_header('Content-type',self.guess_type(str(path)))
            self.send_header('Content-Length',str(length));self.send_header('Accept-Ranges','bytes')
            self.end_headers();return stream
        return super().send_head()
    def copyfile(self,source,outputfile):
        if self.byte_range is None:return super().copyfile(source,outputfile)
        remaining=self.byte_range[1]-self.byte_range[0]+1
        while remaining:
            chunk=source.read(min(1024*256,remaining))
            if not chunk:break
            outputfile.write(chunk);remaining-=len(chunk)
    def log_message(self,*args):pass
ThreadingHTTPServer(('127.0.0.1',8873),ReviewHandler).serve_forever()
