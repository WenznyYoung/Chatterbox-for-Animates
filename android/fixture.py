"""Offline, synthetic Telegram and MCP endpoints on the emulator host."""
import json
import pathlib
import sys
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

folder = pathlib.Path(sys.argv[1])


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def respond(self, result, status=200):
        body = json.dumps(result).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_POST(self):
        data = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        method = self.path.removeprefix("/")
        if method == "mcp":
            if "id" not in data:
                return self.respond({}, 202)
            if data["method"] == "initialize":
                result = dict(protocolVersion="2025-06-18", capabilities={"tools": {}},
                              serverInfo={"name": "runner", "version": "1"})
            else:
                assert data["method"] == "tools/call" and data["params"]["name"] == "ask"
                text = data["params"]["arguments"]["text"]
                marker = str(int((folder / "inbox").read_text()))
                assert "probe-" + marker in text
                result = dict(content=[], structuredContent=dict(status="completed", text="reply-" + marker))
            return self.respond(dict(jsonrpc="2.0", id=data["id"], result=result))

        if method == "getUpdates":
            result = []
            if data["offset"] >= 0:
                for _ in range(25):
                    i = int((folder / "inbox").read_text().strip() or "0")
                    if i > 0 and i >= data["offset"]:
                        msg = {"message_id": i, "date": int(time.time()), "chat": {"id": -7878, "type": "group"},
                               "from": {"id": 55555, "is_bot": False}, "text": "probe-" + str(i)}
                        result = [dict(update_id=i, message=msg)]
                        break
                    time.sleep(.1)
        elif method == "getChat":
            result = dict(id=-7878, type="group", title="Test")
        elif method == "getChatMember":
            result = dict(status="member", user={"id": 22222})
        elif method == "getChatAdministrators":
            result = [dict(status="creator", user={"id": 55555, "is_bot": False})]
        elif method == "getChatMemberCount":
            result = 2
        elif method == "sendChatAction":
            result = True
        elif method == "sendMessage":
            assert data["chat_id"] == -7878
            with (folder / "outbox").open("a") as out:
                print(data["text"], file=out)
            result = {"message_id": 77}
        else:
            raise ValueError(method)
        self.respond(dict(ok=True, result=result))


ThreadingHTTPServer.request_queue_size = 32
ThreadingHTTPServer(("127.0.0.1", 8765), Handler).serve_forever()
