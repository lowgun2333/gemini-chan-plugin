"""Lightweight Antigravity plugin hook handler for Gemini-chan work-status linkage.

Runs in <30ms, writes work_status.json for GeminiChanOverlay.exe, never alters conversation flow.
"""

from __future__ import annotations

import json
import os
from pathlib import Path
import sys
import time


def _data_dir() -> Path:
    plugin_data = (os.environ.get("PLUGIN_DATA") or "").strip()
    if plugin_data:
        return Path(plugin_data)
    return Path.home() / ".gemini" / "antigravity" / "plugin_data" / "gemini-chan"


def main() -> int:
    event = sys.argv[1] if len(sys.argv) > 1 else ""
    payload: dict = {}
    try:
        raw = sys.stdin.read()
        if raw.strip():
            parsed = json.loads(raw)
            if isinstance(parsed, dict):
                payload = parsed
    except Exception:
        payload = {}

    hook_name = str(payload.get("hookEventName") or event)
    model = str(payload.get("modelName") or "")

    status = "idle"
    message = ""
    if hook_name == "PreInvocation":
        status = "working"
        message = "正在帮你全力思考中，交给我吧~"
    elif hook_name == "Stop":
        reason = str(payload.get("terminationReason") or "")
        if reason == "ERROR" or payload.get("error"):
            status = "error"
            message = "哎呀，刚才遇到点小状况，快一起看看吧…"
        elif reason == "USER_CANCELED":
            status = "canceled"
            message = "好嘞，已按你要求先停下来咯~"
        else:
            status = "done"
            message = "任务搞定啦！快来看看成果吧~"

    try:
        data_dir = _data_dir()
        data_dir.mkdir(parents=True, exist_ok=True)
        status_file = data_dir / "work_status.json"
        record = {
            "status": status,
            "event": hook_name,
            "model": model,
            "message": message,
            "ts": int(time.time() * 1000),
        }
        tmp = status_file.with_suffix(".tmp")
        tmp.write_text(json.dumps(record, ensure_ascii=False), encoding="utf-8")
        tmp.replace(status_file)
    except Exception:
        pass

    if hook_name == "Stop":
        sys.stdout.write(json.dumps({"decision": "stop"}))
    else:
        sys.stdout.write("{}")
    sys.stdout.flush()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
