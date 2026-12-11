"""Zero-dependency Python stdio MCP Server for the Gemini-chan Antigravity Plugin."""

from __future__ import annotations

import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import os
from pathlib import Path
import sys
import threading
from typing import Any

from quota_provider import QuotaCollector, format_quota_summary_text, is_overlay_running


SERVER_INFO = {"name": "gemini-chan-pet", "version": "2.1.0"}
MIME_MCP_APP = "text/html;profile=mcp-app"
SIDEBAR_URI = "ui://gemini-chan/sidebar.html"
DASHBOARD_URI = "ui://gemini-chan/dashboard.html"
DEFAULT_UI_DIR = Path(__file__).resolve().parent / "ui" / "dist"

_STDOUT_LOCK = threading.Lock()


def _resolve_ui_dir() -> Path:
    override = (os.environ.get("GEMINI_CHAN_UI_DIR") or "").strip()
    if override:
        return Path(override)
    return DEFAULT_UI_DIR


RESOURCES: list[dict[str, Any]] = [
    {
        "uri": SIDEBAR_URI,
        "name": "Gemini娘 · 伴侣栏",
        "description": "Antigravity 右侧伴侣栏：高清 Gemini 娘互动立绘、悬浮宠快捷开关与 Google AI 订阅额度实时看板。",
        "mimeType": MIME_MCP_APP,
        "_meta": {"ui": {"prefersBorder": False}},
    },
    {
        "uri": DASHBOARD_URI,
        "name": "Gemini娘 · 桌宠配置与额度总览",
        "description": "Antigravity 左侧栏全页视图：dsh-pet 风格桌宠配置中心、窗口吸附悬浮宠控制、多模型组实时订阅额度与历史趋势。",
        "mimeType": MIME_MCP_APP,
        "_meta": {"ui": {"prefersBorder": False}},
    },
]

TOOLS: list[dict[str, Any]] = [
    {
        "name": "gemini_chan_open_dashboard",
        "description": "打开 Gemini 娘全页桌宠配置中心与订阅额度总览，配置窗口吸附悬浮宠（大小、位置、偏移、工作状态联动、碎碎念、人设）并实时查看 Google AI 订阅额度与 DeepSeek 余额。",
        "inputSchema": {
            "type": "object",
            "properties": {},
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": True,
            "destructiveHint": False,
            "openWorldHint": False,
        },
        "_meta": {
            "ui": {"resourceUri": DASHBOARD_URI},
            "com.google.antigravity/ui": {
                "entrypoints": [
                    {"type": "global", "title": "Gemini娘"},
                ]
            },
        },
    },
    {
        "name": "gemini_chan_open_sidebar",
        "description": "在右侧辅助栏打开或更新 Gemini 娘伴侣面板，支持实时查看 Google AI 订阅额度并联动悬浮宠姿势与气泡台词。",
        "inputSchema": {
            "type": "object",
            "properties": {
                "action": {
                    "type": "string",
                    "enum": ["idle", "wink", "wave", "sigh", "angry"],
                    "description": "可选：让 Gemini 娘做出的姿势动作。",
                },
                "message": {
                    "type": "string",
                    "description": "可选：让 Gemini 娘气泡说出的提示语。",
                },
            },
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": True,
            "destructiveHint": False,
            "openWorldHint": False,
        },
        "_meta": {
            "ui": {"resourceUri": SIDEBAR_URI},
            "com.google.antigravity/ui": {
                "entrypoints": [
                    {"type": "aux_pane", "title": "Gemini娘"},
                ]
            },
        },
    },
    {
        "name": "gemini_chan_get_quota",
        "description": "实时查询当前 Google AI（Antigravity）各模型组订阅剩余额度、重置倒计时，以及 DeepSeek 对话余额。",
        "inputSchema": {
            "type": "object",
            "properties": {
                "force": {
                    "type": "boolean",
                    "default": False,
                    "description": "是否绕过 30 秒缓存强制向官方 CLI 刷新最新额度。",
                }
            },
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": True,
            "destructiveHint": False,
            "openWorldHint": True,
        },
    },
    {
        "name": "gemini_chan_control_overlay",
        "description": "控制吸附在 Antigravity 窗口角落的轻量透明 Gemini 娘悬浮宠：启动、关闭、睡觉/唤醒、切换姿势或展示气泡台词。",
        "inputSchema": {
            "type": "object",
            "properties": {
                "action": {
                    "type": "string",
                    "enum": ["start", "stop", "status", "pose", "say", "show_quota", "toggle_sleep"],
                    "description": "悬浮宠控制动作。",
                },
                "pose": {
                    "type": "string",
                    "enum": [
                        "greeting",
                        "idle",
                        "walk",
                        "happy_pet",
                        "dragged",
                        "sleep",
                        "tsundere",
                        "sigh",
                        "wink",
                        "wave",
                        "angry",
                        "idle_breathe",
                        "hair_breeze",
                        "star_orbit",
                        "tail_swish",
                        "stretch",
                        "cheer_jump",
                        "snack_eat",
                        "curious_tilt",
                    ],
                },
                "message": {"type": "string"},
            },
            "required": ["action"],
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": False,
            "destructiveHint": False,
            "openWorldHint": False,
        },
    },
    {
        "name": "gemini_chan_app_refresh_quota",
        "description": "App-only tool: refresh live Google AI subscription quota via official agy CLI and DeepSeek balance.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "force": {"type": "boolean", "default": False},
            },
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": True,
            "destructiveHint": False,
            "openWorldHint": True,
        },
        "_meta": {"ui": {"visibility": ["app"]}},
    },
    {
        "name": "gemini_chan_app_state",
        "description": "App-only tool: read/update persisted preferences, pet_config, or clear quota history in PLUGIN_DATA.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "action": {"type": "string", "enum": ["get", "set_prefs", "set_pet_config", "clear_history"], "default": "get"},
                "auto_refresh_sec": {"type": "integer", "enum": [0, 60, 180, 300, 600]},
                "show_deepseek": {"type": "boolean"},
                "pet_config": {"type": "object"},
            },
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": False,
            "destructiveHint": False,
            "openWorldHint": False,
        },
        "_meta": {"ui": {"visibility": ["app"]}},
    },
    {
        "name": "gemini_chan_app_overlay",
        "description": "App-only tool: start/stop/command the lightweight Antigravity-anchored transparent overlay pet.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "action": {
                    "type": "string",
                    "enum": ["status", "start", "stop", "pose", "say", "show_quota", "toggle_sleep", "test_work"],
                },
                "pose": {
                    "type": "string",
                    "enum": [
                        "greeting",
                        "idle",
                        "walk",
                        "happy_pet",
                        "dragged",
                        "sleep",
                        "tsundere",
                        "sigh",
                        "wink",
                        "wave",
                        "angry",
                        "idle_breathe",
                        "hair_breeze",
                        "star_orbit",
                        "tail_swish",
                        "stretch",
                        "cheer_jump",
                        "snack_eat",
                        "curious_tilt",
                    ],
                },
                "message": {"type": "string"},
            },
            "required": ["action"],
            "additionalProperties": False,
        },
        "annotations": {
            "readOnlyHint": False,
            "destructiveHint": False,
            "openWorldHint": False,
        },
        "_meta": {"ui": {"visibility": ["app"]}},
    },
]


def _write_stdout(payload: dict[str, Any]) -> None:
    raw = (json.dumps(payload, ensure_ascii=False) + "\n").encode("utf-8")
    with _STDOUT_LOCK:
        sys.stdout.buffer.write(raw)
        sys.stdout.buffer.flush()


def _read_ui_html(uri: str) -> str:
    ui_dir = _resolve_ui_dir()
    if uri == SIDEBAR_URI:
        target = ui_dir / "sidebar.html"
    elif uri == DASHBOARD_URI:
        target = ui_dir / "dashboard.html"
    else:
        raise LookupError(f"Unknown resource URI: {uri}")

    if not target.is_file():
        raise FileNotFoundError(f"UI bundle missing: {target}. Run `npm run build` in ui/ first.")
    return target.read_text(encoding="utf-8")


def _handle_overlay_action(collector: QuotaCollector, args: dict[str, Any]) -> tuple[str, dict[str, Any]]:
    action = str(args.get("action") or "status")
    if action == "start":
        res = collector.launch_overlay()
        return ("已启动 Gemini 娘悬浮宠。" if res.get("ok") else f"启动失败：{res.get('error')}", res)
    if action == "stop":
        res = collector.stop_overlay()
        return ("已关闭 Gemini 娘悬浮宠。", res)
    if action == "toggle_sleep":
        st = collector.load_state()
        new_sleep = not bool(st["pet_config"].get("sleeping", False))
        st = collector.update_pet_config({"sleeping": new_sleep})
        return ("已切换睡眠状态。", {"ok": True, "running": is_overlay_running(), "pet_config": st["pet_config"]})
    if action == "pose":
        pose = str(args.get("pose") or "wink")
        msg = str(args.get("message") or "")
        collector.send_overlay_command("pose", pose=pose, message=msg)
        return (f"已让悬浮宠切换姿势 {pose}。", {"ok": True, "running": is_overlay_running()})
    if action == "say":
        msg = str(args.get("message") or "星光信号满格~")
        pose = str(args.get("pose") or "wink")
        collector.send_overlay_command("say", pose=pose, message=msg)
        return ("已向悬浮宠发送气泡消息。", {"ok": True, "running": is_overlay_running()})
    if action == "show_quota":
        collector.send_overlay_command("show_quota")
        return ("已在悬浮宠弹出实时额度面板。", {"ok": True, "running": is_overlay_running()})
    if action == "test_work":
        collector.send_overlay_command("work_test")
        return ("已向悬浮宠触发工作状态演示。", {"ok": True, "running": is_overlay_running()})
    return ("已查询悬浮宠运行状态。", {"ok": True, "running": is_overlay_running(), "work_status": collector.load_work_status()})


def _call_tool(collector: QuotaCollector, name: str, args: dict[str, Any]) -> tuple[str, dict[str, Any]]:
    if name in ("gemini_chan_open_dashboard", "gemini_chan_open_sidebar"):
        payload = collector.get_initial_view_payload()
        if isinstance(args.get("action"), str):
            payload["requested_action"] = args["action"]
        if isinstance(args.get("message"), str) and args["message"].strip():
            payload["requested_message"] = args["message"].strip()
        summary = format_quota_summary_text(payload)
        return (summary, payload)

    if name in ("gemini_chan_get_quota", "gemini_chan_app_refresh_quota"):
        force = bool(args.get("force", False))
        payload = collector.collect(force=force)
        return (format_quota_summary_text(payload), payload)

    if name in ("gemini_chan_control_overlay", "gemini_chan_app_overlay"):
        return _handle_overlay_action(collector, args)

    if name == "gemini_chan_app_state":
        action = str(args.get("action") or "get")
        if action == "set_prefs":
            state = collector.update_preferences(args)
        elif action == "set_pet_config":
            patch = args.get("pet_config") if isinstance(args.get("pet_config"), dict) else {}
            state = collector.update_pet_config(patch)
        elif action == "clear_history":
            state = collector.clear_history()
        else:
            state = collector.load_state()
        state["overlay_running"] = is_overlay_running()
        state["work_status"] = collector.load_work_status()
        return ("已更新 Gemini 娘插件配置。", state)

    raise LookupError(f"Unknown tool: {name}")


def handle_message(collector: QuotaCollector, message: dict[str, Any]) -> dict[str, Any]:
    method = message.get("method")
    params = message.get("params") or {}
    if not isinstance(params, dict):
        raise ValueError("params must be an object")

    if method == "initialize":
        proto = params.get("protocolVersion") or "2025-03-26"
        return {
            "protocolVersion": proto,
            "capabilities": {
                "tools": {},
                "resources": {},
            },
            "serverInfo": SERVER_INFO,
        }

    if method == "ping":
        return {}

    if method == "tools/list":
        return {"tools": TOOLS}

    if method == "resources/list":
        return {"resources": RESOURCES}

    if method == "resources/read":
        uri = params.get("uri")
        if not isinstance(uri, str):
            raise ValueError("resources/read requires string uri")
        html = _read_ui_html(uri)
        return {
            "contents": [
                {
                    "uri": uri,
                    "mimeType": MIME_MCP_APP,
                    "text": html,
                }
            ]
        }

    if method == "tools/call":
        name = params.get("name")
        args = params.get("arguments") or {}
        if not isinstance(name, str) or not isinstance(args, dict):
            raise ValueError("Invalid tools/call parameters")
        try:
            text, structured = _call_tool(collector, name, args)
            return {
                "content": [{"type": "text", "text": text}],
                "structuredContent": structured,
            }
        except (RuntimeError, ValueError, FileNotFoundError, LookupError) as exc:
            return {
                "isError": True,
                "content": [{"type": "text", "text": str(exc)}],
            }

    raise LookupError(f"Unknown MCP method: {method}")


def _dispatch(collector: QuotaCollector, message: dict[str, Any]) -> None:
    reply: dict[str, Any] = {"jsonrpc": "2.0", "id": message["id"]}
    try:
        reply["result"] = handle_message(collector, message)
    except LookupError as exc:
        reply["error"] = {"code": -32601, "message": str(exc)}
    except ValueError as exc:
        reply["error"] = {"code": -32602, "message": str(exc)}
    except Exception as exc:
        reply["error"] = {"code": -32603, "message": f"Gemini-chan MCP internal error: {exc}"}
    _write_stdout(reply)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Gemini-chan Antigravity MCP Server")
    parser.add_argument("--data-dir", dest="data_dir", default=None)
    parser.add_argument("--self-test", action="store_true", help="Fetch live quota once and print JSON")
    parsed = parser.parse_args(argv)

    collector = QuotaCollector(
        data_dir=Path(parsed.data_dir) if parsed.data_dir else None,
    )

    if parsed.self_test:
        res = collector.collect(force=True)
        sys.stdout.buffer.write((json.dumps(res, ensure_ascii=False, indent=2) + "\n").encode("utf-8"))
        sys.stdout.buffer.flush()
        return 0

    with ThreadPoolExecutor(max_workers=6, thread_name_prefix="gc-mcp") as pool:
        for raw_line in sys.stdin.buffer:
            line = raw_line.strip()
            if not line:
                continue
            try:
                message = json.loads(line.decode("utf-8"))
            except (UnicodeDecodeError, ValueError):
                _write_stdout(
                    {
                        "jsonrpc": "2.0",
                        "id": None,
                        "error": {"code": -32700, "message": "Invalid JSON."},
                    }
                )
                continue

            if not isinstance(message, dict) or "id" not in message:
                continue

            if message.get("method") == "tools/call":
                pool.submit(_dispatch, collector, message)
            else:
                _dispatch(collector, message)
    return 0


if __name__ == "__main__":
    sys.exit(main())
