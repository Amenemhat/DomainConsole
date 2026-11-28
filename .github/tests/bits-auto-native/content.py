"""Loopback-only payloads controlling BITS scheduling on a disposable runner."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import re
import sys
import time


class Fixture(BaseHTTPRequestHandler):
    def body(self, head=False):
        sizes = {"/Content/Lab/selected.cab": 512 * 1024, "/Content/Lab/blocker.cab": 64 * 2**20}
        total = sizes.get(self.path)
        if not total:
            self.send_error(404)
            return
        start, end = 0, total - 1
        header = self.headers.get("Range")
        if header:
            match = re.fullmatch(r"bytes=(\d+)-(\d*)", header)
            if not match or int(match[1]) > end:
                self.send_error(416)
                return
            start = int(match[1])
            if match[2]:
                end = min(end, int(match[2]))
        self.send_response(206 if header else 200)
        self.send_header("Content-Type", "application/octet-stream")
        self.send_header("Content-Length", str(end - start + 1))
        self.send_header("Last-Modified", "Tue, 01 Sep 2026 00:00:00 GMT")
        self.send_header("Accept-Ranges", "bytes")
        if header:
            self.send_header("Content-Range", f"bytes {start}-{end}/{total}")
        self.end_headers()
        if not head:
            try:
                for offset in range(start, end + 1, 16384):
                    self.wfile.write(b"\0" * min(end + 1 - offset, 16384))
                    if self.path.endswith("blocker.cab"):
                        if not Path(sys.argv[1]).with_name("release.txt").exists():
                            time.sleep(.4)
                    elif not Path(sys.argv[1]).with_name("release.txt").exists():
                        time.sleep(.10)
            except (BrokenPipeError, ConnectionResetError):
                pass

    def do_HEAD(self):
        self.body(head=True)

    def do_GET(self):
        self.body()


with ThreadingHTTPServer(("127.0.0.1", 0), Fixture) as server:
    Path(sys.argv[1]).write_text(str(server.server_port), encoding="ascii")
    server.serve_forever()
