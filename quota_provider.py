"""Official Google AI (Antigravity CLI) & DeepSeek quota collector + persistent state & overlay control.

Zero third-party dependencies (Python standard library only).
"""

from __future__ import annotations

from datetime import datetime, timezone
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import threading
import time
from typing import Any
import urllib.error
import urllib.request


DEFAULT_CACHE_TTL_SEC = 30.0
MAX_HISTORY_POINTS = 60
AGY_TIMEOUT_SEC = 25.0
DEEPSEEK_TIMEOUT_SEC = 6.0

PRICING_URL = "https://antigravity.google/pricing/"
GOOGLE_ONE_URL = "https://one.google.com/ai/credits"
AISTUDIO_USAGE_URL = "https://aistudio.google.com/usage"

PLUGIN_ROOT = Path(__file__).resolve().parent
OVERLAY_EXE = PLUGIN_ROOT / "bin" / "GeminiChanOverlay.exe"

DEFAULT_PET_CONFIG: dict[str, Any] = {
    "name": "Gemini娘",
    "width_px": 175,
    "display_mode": "antigravity",  # "antigravity" | "desktop" | "hidden"
    "anchor": "bottom-right",  # "top-right" | "bottom-right" | "bottom-left" | "top-left"
    "offset_x": 28,
    "offset_y": 24,
    "quota_enabled": True,
    "work_status_enabled": True,
    "chatter_enabled": True,
    "patrol_enabled": True,
    "snap_to_bottom": False,
    "always_on_top": True,
    "pinned": False,
    "sleeping": False,
    "show_name_on_hover": True,
    "persona": "元气灵动、聪明贴心，自带一点小傲娇和猫系小脾气的星光猫耳助手。",
}


def find_agy_exe() -> str | None:
    """Locate official Antigravity CLI executable."""
    env_bin = (os.environ.get("AGY_BIN") or "").strip()
    if env_bin and Path(env_bin).is_file():
        return env_bin

    candidates: list[Path] = []
    local_app_data = os.environ.get("LOCALAPPDATA")
    if local_app_data:
        candidates.append(Path(local_app_data) / "agy" / "bin" / "agy.exe")
    home = Path.home()
    candidates.extend(
        [
            home / "AppData" / "Local" / "agy" / "bin" / "agy.exe",
            home / ".local" / "bin" / "agy",
            home / ".local" / "bin" / "agy.exe",
        ]
    )
    for path in candidates:
        if path.is_file():
            return str(path)

    return shutil.which("agy")


def format_reset_countdown(reset_iso: str | None, now_utc: datetime | None = None) -> tuple[str, str]:
    """Return (countdown_zh, local_time_label) from an ISO 8601 UTC timestamp."""
    if not reset_iso:
        return ("", "")
    try:
        iso_norm = reset_iso.strip()
        if iso_norm.endswith("Z"):
            iso_norm = iso_norm[:-1] + "+00:00"
        dt = datetime.fromisoformat(iso_norm)
        if dt.tzinfo is None:
            dt = dt.replace(tzinfo=timezone.utc)
        now = now_utc or datetime.now(timezone.utc)
        delta_sec = int((dt - now).total_seconds())
        local_dt = dt.astimezone()
        now_local = now.astimezone()

        if local_dt.date() == now_local.date():
            local_label = f"今天 {local_dt.strftime('%H:%M')}"
        else:
            local_label = local_dt.strftime("%m/%d %H:%M")

        if delta_sec <= 0:
            return ("即将重置", local_label)

        days, rem = divmod(delta_sec, 86400)
        hours, rem = divmod(rem, 3600)
        mins = max(1, rem // 60)
        if days > 0:
            return (f"{days}天{hours}小时后重置", local_label)
        if hours > 0:
            return (f"{hours}小时{mins}分后重置", local_label)
        return (f"{mins}分钟后重置", local_label)
    except Exception:
        return ("", reset_iso)


def _friendly_bucket_label(window: str, raw_name: str) -> str:
    w = (window or "").lower()
    if w == "5h" or "five hour" in raw_name.lower():
        return "5 小时额度"
    if w == "weekly" or "weekly" in raw_name.lower():
        return "每周额度"
    if w == "daily" or "daily" in raw_name.lower():
        return "每日额度"
    return raw_name or window or "配额"


def _friendly_group_name(name: str) -> str:
    low = (name or "").lower()
    if "gemini" in low:
        return "Gemini 模型组"
    if "claude" in low or "gpt" in low:
        return "Claude / GPT 模型组"
    return name or "未知模型组"


def _extract_models_from_description(desc: str) -> list[str]:
    if not desc:
        return []
    m = re.search(r"Models within this group:\s*(.+)$", desc.strip(), re.IGNORECASE)
    if not m:
        return []
    return [item.strip() for item in m.group(1).split(",") if item.strip()]


def parse_agy_usage_payload(raw_stdout: str, now_utc: datetime | None = None) -> dict[str, Any]:
    """Parse `agy usage --json` stdout into normalized quota payload."""
    text = (raw_stdout or "").strip()
    if not text:
        raise ValueError("agy usage 返回为空")

    json_start = text.find("{")
    if json_start < 0:
        raise ValueError("未在 agy usage 输出中找到 JSON")
    payload = json.loads(text[json_start:])

    status = str(payload.get("status") or "").upper()
    if status and status != "SUCCESS":
        err_msg = payload.get("error") or payload.get("response") or f"status={status}"
        raise RuntimeError(f"agy usage 返回异常：{err_msg}")

    cmd = payload.get("command") or {}
    data = cmd.get("data") if isinstance(cmd, dict) else None
    raw_groups = data.get("groups") if isinstance(data, dict) else None

    groups: list[dict[str, Any]] = []
    min_fraction: float | None = None

    if isinstance(raw_groups, list) and raw_groups:
        for grp in raw_groups:
            if not isinstance(grp, dict):
                continue
            raw_gname = str(grp.get("name") or "")
            raw_gdesc = str(grp.get("description") or "")
            buckets_out: list[dict[str, Any]] = []
            for b in grp.get("buckets") or []:
                if not isinstance(b, dict):
                    continue
                frac = b.get("remaining_fraction")
                pct: float | None = None
                if isinstance(frac, (int, float)):
                    frac_clamped = max(0.0, min(1.0, float(frac)))
                    pct = round(frac_clamped * 100.0, 1)
                    if min_fraction is None or frac_clamped < min_fraction:
                        min_fraction = frac_clamped
                reset_time = b.get("reset_time") or None
                countdown_zh, local_reset = format_reset_countdown(reset_time, now_utc=now_utc)
                window = str(b.get("window") or "")
                raw_bname = str(b.get("name") or "")
                buckets_out.append(
                    {
                        "id": str(b.get("id") or f"{raw_gname}-{window}"),
                        "name": raw_bname,
                        "label": _friendly_bucket_label(window, raw_bname),
                        "window": window,
                        "remaining_fraction": float(frac) if isinstance(frac, (int, float)) else None,
                        "remaining_pct": pct,
                        "reset_time": reset_time,
                        "reset_countdown": countdown_zh,
                        "reset_local": local_reset,
                        "description": str(b.get("description") or ""),
                    }
                )
            groups.append(
                {
                    "name": raw_gname,
                    "label": _friendly_group_name(raw_gname),
                    "description": raw_gdesc,
                    "models": _extract_models_from_description(raw_gdesc),
                    "buckets": buckets_out,
                }
            )
    else:
        resp_text = str(payload.get("response") or "")
        by_group: dict[str, list[dict[str, Any]]] = {}
        for line in resp_text.splitlines():
            parts = [p.strip() for p in line.split("\t")]
            if len(parts) < 3:
                continue
            gname, bname, val_str = parts[0], parts[1], parts[2]
            reset_time = parts[3] if len(parts) > 3 and parts[3] else None
            m_pct = re.search(r"(\d+(?:\.\d+)?)\s*%", val_str)
            pct = float(m_pct.group(1)) if m_pct else None
            frac = round(pct / 100.0, 4) if pct is not None else None
            if frac is not None and (min_fraction is None or frac < min_fraction):
                min_fraction = frac
            win = "5h" if "five" in bname.lower() or "5" in bname else ("weekly" if "week" in bname.lower() else "")
            countdown_zh, local_reset = format_reset_countdown(reset_time, now_utc=now_utc)
            by_group.setdefault(gname, []).append(
                {
                    "id": f"{gname}-{win or bname}",
                    "name": bname,
                    "label": _friendly_bucket_label(win, bname),
                    "window": win,
                    "remaining_fraction": frac,
                    "remaining_pct": pct,
                    "reset_time": reset_time,
                    "reset_countdown": countdown_zh,
                    "reset_local": local_reset,
                    "description": "",
                }
            )
        for gname, blist in by_group.items():
            groups.append(
                {
                    "name": gname,
                    "label": _friendly_group_name(gname),
                    "description": "",
                    "models": [],
                    "buckets": blist,
                }
            )

    if min_fraction is None:
        health = "unknown"
    elif min_fraction < 0.20:
        health = "critical"
    elif min_fraction < 0.50:
        health = "warning"
    else:
        health = "healthy"

    pet_action, pet_comment = _build_pet_reaction(groups, health)

    return {
        "supported": True,
        "available": True,
        "source": "agy usage --json",
        "health": health,
        "min_remaining_pct": round(min_fraction * 100.0, 1) if min_fraction is not None else None,
        "summary_note": str((data or {}).get("description") or ""),
        "groups": groups,
        "pet_action": pet_action,
        "pet_comment": pet_comment,
        "error": None,
        "pricing_url": PRICING_URL,
        "account_url": GOOGLE_ONE_URL,
        "aistudio_url": AISTUDIO_USAGE_URL,
    }


def _build_pet_reaction(groups: list[dict[str, Any]], health: str) -> tuple[str, str]:
    gemini_5h: dict[str, Any] | None = None
    gemini_wk: dict[str, Any] | None = None
    for g in groups:
        if "gemini" in g.get("name", "").lower():
            for b in g.get("buckets") or []:
                if b.get("window") == "5h":
                    gemini_5h = b
                elif b.get("window") == "weekly":
                    gemini_wk = b

    if gemini_5h and gemini_5h.get("remaining_pct") is not None:
        pct = gemini_5h["remaining_pct"]
        reset_cd = gemini_5h.get("reset_countdown") or ""
        suffix = f"（{reset_cd}）" if reset_cd else ""
        if health == "critical":
            return ("angry", f"警报警报！Gemini 5小时额度只剩 {pct:.0f}% 啦{suffix}，省着点用笨蛋！")
        if health == "warning":
            return ("sigh", f"Gemini 5小时额度还剩 {pct:.0f}%{suffix}，记得合理分配大任务哦~")
        wk_part = f"、周额度 {gemini_wk['remaining_pct']:.0f}%" if gemini_wk and gemini_wk.get("remaining_pct") is not None else ""
        return ("wink", f"星光配额充足！Gemini 5小时剩余 {pct:.0f}%{wk_part}，继续冲呀~")

    if health == "critical":
        return ("angry", "呜哇！订阅额度告急啦，先歇会儿等重置吧！")
    if health == "warning":
        return ("sigh", "订阅额度用掉过半咯，注意节奏呀~")
    if health == "healthy":
        return ("wink", "配额状态健康，今天也能元气满满写代码！")
    return ("sigh", "还没拿到最新配额数据，点刷新试试看吧~")


def read_deepseek_config_from_yaml(conf_path: str | Path | None) -> tuple[str, str | None]:
    """Read deepseek_llm.llm_api_key and model from Open-LLM-VTuber conf.yaml without PyYAML."""
    env_key = (os.environ.get("DEEPSEEK_API_KEY") or "").strip()
    env_model = (os.environ.get("DEEPSEEK_MODEL") or "").strip() or None
    if env_key:
        return (env_key, env_model)

    if not conf_path:
        return ("", None)
    p = Path(conf_path)
    if not p.is_file():
        return ("", None)

    try:
        lines = p.read_text(encoding="utf-8", errors="ignore").splitlines()
    except OSError:
        return ("", None)

    in_section = False
    section_indent = -1
    api_key = ""
    model: str | None = None

    for raw in lines:
        stripped = raw.strip()
        if not stripped or stripped.startswith("#"):
            continue
        indent = len(raw) - len(raw.lstrip(" "))
        if not in_section:
            if re.match(r"^deepseek_llm\s*:", stripped):
                in_section = True
                section_indent = indent
            continue
        if indent <= section_indent:
            break
        m = re.match(r"^([A-Za-z0-9_]+)\s*:\s*(.*)$", stripped)
        if not m:
            continue
        k, v = m.group(1), m.group(2).strip()
        if v and v[0] in ("'", '"'):
            quote = v[0]
            end = v.find(quote, 1)
            v = v[1:end] if end > 0 else v.strip(quote)
        else:
            v = v.split("#", 1)[0].strip()
        if k == "llm_api_key":
            api_key = v
        elif k == "model":
            model = v or None

    return (api_key, model)


def fetch_deepseek_quota() -> dict[str, Any]:
    """Query DeepSeek official /user/balance endpoint using standard library urllib."""
    result: dict[str, Any] = {
        "available": False,
        "currency": "CNY",
        "total_balance": None,
        "topped_up_balance": None,
        "granted_balance": None,
        "model": None,
        "error": None,
    }

    conf_path = (os.environ.get("GEMINI_CHAN_VTUBER_CONF") or "").strip() or None
    api_key, model = read_deepseek_config_from_yaml(conf_path)
    result["model"] = model
    if not api_key or api_key in ("YOUR_DEEPSEEK_API_KEY", "Your DeepSeek API key"):
        return result

    req = urllib.request.Request(
        "https://api.deepseek.com/user/balance",
        headers={
            "Authorization": f"Bearer {api_key}",
            "Accept": "application/json",
            "User-Agent": "gemini-chan-antigravity-plugin/1.0",
        },
        method="GET",
    )
    try:
        with urllib.request.urlopen(req, timeout=DEEPSEEK_TIMEOUT_SEC) as resp:
            if resp.status != 200:
                result["error"] = f"HTTP {resp.status}"
                return result
            payload = json.loads(resp.read().decode("utf-8"))
        infos = payload.get("balance_infos") or []
        info = infos[0] if infos else {}
        result.update(
            {
                "available": bool(payload.get("is_available", False)),
                "currency": info.get("currency", "CNY"),
                "total_balance": info.get("total_balance"),
                "topped_up_balance": info.get("topped_up_balance"),
                "granted_balance": info.get("granted_balance"),
            }
        )
    except urllib.error.HTTPError as exc:
        result["error"] = f"HTTP {exc.code}"
    except Exception as exc:
        result["error"] = f"查询失败: {type(exc).__name__}"
    return result


def is_overlay_running() -> bool:
    """Check whether GeminiChanOverlay.exe is currently running on Windows."""
    if os.name != "nt":
        return False
    try:
        creationflags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
        proc = subprocess.run(
            ["tasklist", "/FI", "IMAGENAME eq GeminiChanOverlay.exe", "/NH"],
            capture_output=True,
            text=True,
            encoding="utf-8",
            errors="ignore",
            timeout=3,
            creationflags=creationflags,
        )
        return "GeminiChanOverlay.exe" in (proc.stdout or "")
    except Exception:
        return False


class QuotaCollector:
    """Thread-safe collector with in-memory TTL cache, persistent state & overlay IPC."""

    def __init__(
        self,
        data_dir: Path | None = None,
        cache_ttl_sec: float = DEFAULT_CACHE_TTL_SEC,
    ) -> None:
        self.data_dir = Path(data_dir) if data_dir else (Path.home() / ".gemini" / "antigravity" / "plugin_data" / "gemini-chan")
        self.state_file = self.data_dir / "state.json"
        self.command_file = self.data_dir / "overlay_command.json"
        self.work_status_file = self.data_dir / "work_status.json"
        self.cache_ttl_sec = cache_ttl_sec
        self._lock = threading.Lock()
        self._last_fetch_mono: float = 0.0
        self._cached_snapshot: dict[str, Any] | None = None

    def load_state(self) -> dict[str, Any]:
        default_state: dict[str, Any] = {
            "preferences": {"auto_refresh_sec": 300, "show_deepseek": True},
            "pet_config": dict(DEFAULT_PET_CONFIG),
            "last_snapshot": None,
            "history": [],
        }
        try:
            if self.state_file.is_file():
                raw = json.loads(self.state_file.read_text(encoding="utf-8-sig"))
                if isinstance(raw, dict):
                    prefs = dict(default_state["preferences"])
                    if isinstance(raw.get("preferences"), dict):
                        prefs.update(raw["preferences"])
                    pet_cfg = dict(DEFAULT_PET_CONFIG)
                    if isinstance(raw.get("pet_config"), dict):
                        pet_cfg.update(raw["pet_config"])
                    return {
                        "preferences": prefs,
                        "pet_config": pet_cfg,
                        "last_snapshot": raw.get("last_snapshot"),
                        "history": raw.get("history") if isinstance(raw.get("history"), list) else [],
                    }
        except Exception:
            pass
        return default_state

    def _save_state(self, state: dict[str, Any]) -> None:
        try:
            self.data_dir.mkdir(parents=True, exist_ok=True)
            tmp = self.state_file.with_suffix(".tmp")
            tmp.write_text(json.dumps(state, ensure_ascii=False, indent=2), encoding="utf-8")
            tmp.replace(self.state_file)
        except Exception:
            pass

    def load_work_status(self) -> dict[str, Any]:
        try:
            if self.work_status_file.is_file():
                data = json.loads(self.work_status_file.read_text(encoding="utf-8"))
                if isinstance(data, dict):
                    return data
        except Exception:
            pass
        return {"status": "idle", "message": "", "ts": 0}

    def send_overlay_command(self, cmd: str, **extra: Any) -> dict[str, Any]:
        """Write an atomic command file consumed by GeminiChanOverlay.exe."""
        payload = {"id": int(time.time() * 1000), "cmd": cmd, **extra}
        try:
            self.data_dir.mkdir(parents=True, exist_ok=True)
            tmp = self.command_file.with_suffix(".tmp")
            tmp.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
            tmp.replace(self.command_file)
        except Exception:
            pass
        return payload

    def launch_overlay(self) -> dict[str, Any]:
        if not OVERLAY_EXE.is_file():
            return {"ok": False, "running": False, "error": f"未找到悬浮宠程序：{OVERLAY_EXE}"}
        if is_overlay_running():
            self.send_overlay_command("show")
            return {"ok": True, "running": True, "already_running": True}
        try:
            # Clear stale quit/old commands before spawning a fresh overlay process
            try:
                if self.command_file.is_file():
                    self.command_file.unlink()
            except OSError:
                pass
            # Launch detached via cmd/explorer-safe process group so it outlives short commands
            creationflags = (
                getattr(subprocess, "DETACHED_PROCESS", 0)
                | getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0)
                | getattr(subprocess, "CREATE_NO_WINDOW", 0)
            )
            subprocess.Popen(
                [str(OVERLAY_EXE), "--data-dir", str(self.data_dir), "--plugin-root", str(PLUGIN_ROOT)],
                cwd=str(PLUGIN_ROOT),
                close_fds=True,
                creationflags=creationflags,
            )
            time.sleep(0.5)
            return {"ok": True, "running": is_overlay_running(), "already_running": False}
        except Exception as exc:
            return {"ok": False, "running": False, "error": str(exc)}

    def stop_overlay(self) -> dict[str, Any]:
        self.send_overlay_command("quit")
        time.sleep(0.35)
        if is_overlay_running() and os.name == "nt":
            try:
                creationflags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
                subprocess.run(
                    ["taskkill", "/F", "/IM", "GeminiChanOverlay.exe"],
                    capture_output=True,
                    timeout=3,
                    creationflags=creationflags,
                )
            except Exception:
                pass
        return {"ok": True, "running": is_overlay_running()}

    def update_preferences(self, patch: dict[str, Any]) -> dict[str, Any]:
        with self._lock:
            state = self.load_state()
            prefs = state["preferences"]
            if "auto_refresh_sec" in patch:
                val = patch["auto_refresh_sec"]
                if isinstance(val, (int, float)) and val in (0, 60, 180, 300, 600):
                    prefs["auto_refresh_sec"] = int(val)
            if "show_deepseek" in patch and isinstance(patch["show_deepseek"], bool):
                prefs["show_deepseek"] = patch["show_deepseek"]
            self._save_state(state)
        self.send_overlay_command("reload")
        return state

    def update_pet_config(self, patch: dict[str, Any]) -> dict[str, Any]:
        with self._lock:
            state = self.load_state()
            cfg = state["pet_config"]
            if isinstance(patch.get("name"), str) and patch["name"].strip():
                cfg["name"] = patch["name"].strip()[:24]
            if isinstance(patch.get("width_px"), (int, float)):
                cfg["width_px"] = max(90, min(360, int(patch["width_px"])))
            if patch.get("display_mode") in ("antigravity", "desktop", "hidden"):
                cfg["display_mode"] = patch["display_mode"]
            if patch.get("anchor") in ("top-right", "bottom-right", "bottom-left", "top-left"):
                cfg["anchor"] = patch["anchor"]
            if isinstance(patch.get("offset_x"), (int, float)):
                cfg["offset_x"] = max(-400, min(4000, int(patch["offset_x"])))
            if isinstance(patch.get("offset_y"), (int, float)):
                cfg["offset_y"] = max(-400, min(4000, int(patch["offset_y"])))
            for bkey in (
                "quota_enabled",
                "work_status_enabled",
                "chatter_enabled",
                "patrol_enabled",
                "snap_to_bottom",
                "always_on_top",
                "pinned",
                "sleeping",
                "show_name_on_hover",
            ):
                if isinstance(patch.get(bkey), bool):
                    cfg[bkey] = patch[bkey]
            if isinstance(patch.get("persona"), str):
                cfg["persona"] = patch["persona"].strip()[:300]
            self._save_state(state)
        self.send_overlay_command("reload")
        return state

    def clear_history(self) -> dict[str, Any]:
        with self._lock:
            state = self.load_state()
            state["history"] = []
            self._save_state(state)
            return state

    def get_initial_view_payload(self) -> dict[str, Any]:
        """Fast non-blocking payload for instant UI open."""
        with self._lock:
            state = self.load_state()
            snap = self._cached_snapshot or state.get("last_snapshot")
            now_mono = time.monotonic()
            fresh = self._cached_snapshot is not None and (now_mono - self._last_fetch_mono) < self.cache_ttl_sec
            return {
                "snapshot": snap,
                "history": state.get("history") or [],
                "preferences": state.get("preferences") or {"auto_refresh_sec": 300, "show_deepseek": True},
                "pet_config": state.get("pet_config") or dict(DEFAULT_PET_CONFIG),
                "work_status": self.load_work_status(),
                "overlay_running": is_overlay_running(),
                "overlay_available": OVERLAY_EXE.is_file(),
                "needs_refresh": not fresh,
                "agy_installed": find_agy_exe() is not None,
            }

    def fetch_antigravity_live(self) -> dict[str, Any]:
        agy_exe = find_agy_exe()
        if not agy_exe:
            return {
                "supported": False,
                "available": False,
                "source": "agy usage --json",
                "health": "unknown",
                "min_remaining_pct": None,
                "summary_note": "",
                "groups": [],
                "pet_action": "sigh",
                "pet_comment": "还没找到官方 agy CLI 呢，装好后本小姐就能帮你实时盯额度啦！",
                "error": "未找到官方 Antigravity CLI (agy.exe)。请运行官方安装脚本：irm https://antigravity.google/cli/install.ps1 | iex",
                "pricing_url": PRICING_URL,
                "account_url": GOOGLE_ONE_URL,
                "aistudio_url": AISTUDIO_USAGE_URL,
            }

        creationflags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
        try:
            proc = subprocess.run(
                [agy_exe, "usage", "--json"],
                capture_output=True,
                text=True,
                encoding="utf-8",
                errors="replace",
                timeout=AGY_TIMEOUT_SEC,
                creationflags=creationflags,
            )
        except subprocess.TimeoutExpired:
            return {
                "supported": True,
                "available": False,
                "source": "agy usage --json",
                "health": "unknown",
                "min_remaining_pct": None,
                "summary_note": "",
                "groups": [],
                "pet_action": "sigh",
                "pet_comment": "官方额度查询有点慢超时了，稍后再点刷新试试看吧~",
                "error": f"agy usage --json 超时（>{int(AGY_TIMEOUT_SEC)}s）",
                "pricing_url": PRICING_URL,
                "account_url": GOOGLE_ONE_URL,
                "aistudio_url": AISTUDIO_USAGE_URL,
            }
        except OSError as exc:
            return {
                "supported": False,
                "available": False,
                "source": "agy usage --json",
                "health": "unknown",
                "min_remaining_pct": None,
                "summary_note": "",
                "groups": [],
                "pet_action": "sigh",
                "pet_comment": "启动 agy CLI 失败了，检查一下安装路径吧~",
                "error": f"无法执行 agy.exe: {exc}",
                "pricing_url": PRICING_URL,
                "account_url": GOOGLE_ONE_URL,
                "aistudio_url": AISTUDIO_USAGE_URL,
            }

        if proc.returncode != 0:
            err_detail = (proc.stderr or proc.stdout or "").strip()
            if len(err_detail) > 220:
                err_detail = err_detail[:220] + "..."
            return {
                "supported": True,
                "available": False,
                "source": "agy usage --json",
                "health": "unknown",
                "min_remaining_pct": None,
                "summary_note": "",
                "groups": [],
                "pet_action": "sigh",
                "pet_comment": "agy 返回了错误，可能需要在终端登录一次或切回 Google 账号模式哦~",
                "error": err_detail or f"agy 退出码 {proc.returncode}",
                "pricing_url": PRICING_URL,
                "account_url": GOOGLE_ONE_URL,
                "aistudio_url": AISTUDIO_USAGE_URL,
            }

        try:
            return parse_agy_usage_payload(proc.stdout)
        except Exception as exc:
            return {
                "supported": True,
                "available": False,
                "source": "agy usage --json",
                "health": "unknown",
                "min_remaining_pct": None,
                "summary_note": "",
                "groups": [],
                "pet_action": "sigh",
                "pet_comment": "额度数据格式解析出了点小状况，点刷新重试一下吧~",
                "error": str(exc),
                "pricing_url": PRICING_URL,
                "account_url": GOOGLE_ONE_URL,
                "aistudio_url": AISTUDIO_USAGE_URL,
            }

    def collect(self, *, force: bool = False) -> dict[str, Any]:
        """Collect Antigravity + DeepSeek quotas, update history, and return full envelope."""
        with self._lock:
            now_mono = time.monotonic()
            if not force and self._cached_snapshot is not None and (now_mono - self._last_fetch_mono) < self.cache_ttl_sec:
                state = self.load_state()
                snap = dict(self._cached_snapshot)
                snap["cached"] = True
                return {
                    "snapshot": snap,
                    "history": state.get("history") or [],
                    "preferences": state.get("preferences") or {"auto_refresh_sec": 300, "show_deepseek": True},
                    "pet_config": state.get("pet_config") or dict(DEFAULT_PET_CONFIG),
                    "work_status": self.load_work_status(),
                    "overlay_running": is_overlay_running(),
                    "overlay_available": OVERLAY_EXE.is_file(),
                    "needs_refresh": False,
                    "agy_installed": find_agy_exe() is not None,
                }

        agy_data = self.fetch_antigravity_live()
        ds_data = fetch_deepseek_quota()
        fetched_at = datetime.now(timezone.utc).isoformat().replace("+00:00", "Z")
        fetched_local = datetime.now().strftime("%H:%M:%S")

        snapshot: dict[str, Any] = {
            "fetched_at": fetched_at,
            "fetched_local": fetched_local,
            "cached": False,
            "antigravity": agy_data,
            "deepseek": ds_data,
        }

        with self._lock:
            state = self.load_state()
            self._cached_snapshot = snapshot
            self._last_fetch_mono = time.monotonic()
            state["last_snapshot"] = snapshot
            if agy_data.get("available"):
                self._append_history_point(state, agy_data, fetched_at)
            self._save_state(state)
            return {
                "snapshot": snapshot,
                "history": state.get("history") or [],
                "preferences": state.get("preferences") or {"auto_refresh_sec": 300, "show_deepseek": True},
                "pet_config": state.get("pet_config") or dict(DEFAULT_PET_CONFIG),
                "work_status": self.load_work_status(),
                "overlay_running": is_overlay_running(),
                "overlay_available": OVERLAY_EXE.is_file(),
                "needs_refresh": False,
                "agy_installed": True,
            }

    def _append_history_point(self, state: dict[str, Any], agy_data: dict[str, Any], fetched_at: str) -> None:
        point: dict[str, Any] = {
            "ts": fetched_at,
            "time_label": datetime.now().strftime("%H:%M"),
            "gemini_5h": None,
            "gemini_weekly": None,
            "third_party_5h": None,
            "third_party_weekly": None,
        }
        for grp in agy_data.get("groups") or []:
            gname = (grp.get("name") or "").lower()
            is_gemini = "gemini" in gname
            for b in grp.get("buckets") or []:
                pct = b.get("remaining_pct")
                win = b.get("window")
                if is_gemini and win == "5h":
                    point["gemini_5h"] = pct
                elif is_gemini and win == "weekly":
                    point["gemini_weekly"] = pct
                elif not is_gemini and win == "5h":
                    point["third_party_5h"] = pct
                elif not is_gemini and win == "weekly":
                    point["third_party_weekly"] = pct

        history: list[dict[str, Any]] = state.setdefault("history", [])
        if history:
            last = history[-1]
            try:
                last_dt = datetime.fromisoformat(str(last.get("ts", "")).replace("Z", "+00:00"))
                cur_dt = datetime.fromisoformat(fetched_at.replace("Z", "+00:00"))
                elapsed = (cur_dt - last_dt).total_seconds()
            except Exception:
                elapsed = 9999
            same_vals = (
                last.get("gemini_5h") == point["gemini_5h"]
                and last.get("gemini_weekly") == point["gemini_weekly"]
                and last.get("third_party_5h") == point["third_party_5h"]
            )
            if elapsed < 300 and same_vals:
                last["ts"] = fetched_at
                last["time_label"] = point["time_label"]
                return

        history.append(point)
        if len(history) > MAX_HISTORY_POINTS:
            state["history"] = history[-MAX_HISTORY_POINTS:]


def format_quota_summary_text(envelope: dict[str, Any]) -> str:
    """Produce concise plain-text summary for the LLM and CLI surfaces."""
    snap = envelope.get("snapshot") or {}
    if not snap:
        return "Gemini娘额度看板已打开，正在刷新实时 Google AI 订阅额度..."

    lines: list[str] = []
    agy = snap.get("antigravity") or {}
    if agy.get("available"):
        lines.append("【Google AI / Antigravity 实时订阅额度】")
        for grp in agy.get("groups") or []:
            glabel = grp.get("label") or grp.get("name") or "模型组"
            parts = []
            for b in grp.get("buckets") or []:
                pct = b.get("remaining_pct")
                pct_str = f"{pct:.1f}%" if isinstance(pct, (int, float)) else "未知"
                cd = b.get("reset_countdown") or ""
                extra = f" ({cd})" if cd else ""
                parts.append(f"{b.get('label') or b.get('name')}: {pct_str}{extra}")
            lines.append(f"- {glabel}: " + " | ".join(parts))
    else:
        lines.append(f"【Google AI / Antigravity 订阅额度】暂不可用：{agy.get('error') or '未知原因'}")

    ds = snap.get("deepseek") or {}
    if ds.get("total_balance") is not None:
        sym = "$" if ds.get("currency") == "USD" else "¥"
        lines.append(f"【DeepSeek 实时余额】{sym}{ds['total_balance']} {ds.get('currency', 'CNY')} (模型: {ds.get('model') or 'deepseek'})")
    elif ds.get("error"):
        lines.append(f"【DeepSeek 余额】{ds['error']}")

    if snap.get("fetched_local"):
        lines.append(f"更新时间：{snap['fetched_local']}")
    return "\n".join(lines)
