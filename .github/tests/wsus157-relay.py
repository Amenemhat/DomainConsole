import os
import select
import socket
import socketserver
import sys
import time


class Relay(socketserver.BaseRequestHandler):
    def handle(self):
        while os.path.exists(sys.argv[1]):
            time.sleep(0.1)
        try:
            with socket.create_connection(("127.0.0.1", 8530), timeout=10) as upstream:
                upstream.settimeout(None)
                connections = {upstream: self.request, self.request: upstream}
                while True:
                    readable, _, _ = select.select(list(connections), [], [], 90)
                    if not readable:
                        return
                    for source in readable:
                        data = source.recv(65536)
                        if not data:
                            return
                        connections[source].sendall(data)
        except OSError:
            pass


with socketserver.ThreadingTCPServer(("127.0.0.1", 18530), Relay) as server:
    server.daemon_threads = True
    server.serve_forever()
