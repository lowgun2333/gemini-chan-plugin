import {
  applyDocumentTheme,
  applyHostStyleVariables,
  type McpUiHostContext,
} from "@modelcontextprotocol/ext-apps";
import type { PetAction } from "./pet-stage.js";

export interface QuotaBucket {
  id: string;
  name: string;
  label: string;
  window: string;
  remaining_fraction: number | null;
  remaining_pct: number | null;
  reset_time: string | null;
  reset_countdown: string;
  reset_local: string;
  description: string;
}

export interface QuotaGroup {
  name: string;
  label: string;
  description: string;
  models: string[];
  buckets: QuotaBucket[];
}

export interface AntigravityQuota {
  supported: boolean;
  available: boolean;
  source: string;
  health: "healthy" | "warning" | "critical" | "unknown";
  min_remaining_pct: number | null;
  summary_note: string;
  groups: QuotaGroup[];
  pet_action: PetAction;
  pet_comment: string;
  error: string | null;
  pricing_url: string;
  account_url: string;
  aistudio_url: string;
}

export interface DeepSeekQuota {
  available: boolean;
  currency: string;
  total_balance: string | number | null;
  topped_up_balance: string | number | null;
  granted_balance: string | number | null;
  model: string | null;
  error: string | null;
}

export interface QuotaSnapshot {
  fetched_at: string;
  fetched_local: string;
  cached?: boolean;
  antigravity: AntigravityQuota;
  deepseek: DeepSeekQuota;
}

export interface HistoryPoint {
  ts: string;
  time_label: string;
  gemini_5h: number | null;
  gemini_weekly: number | null;
  third_party_5h: number | null;
  third_party_weekly: number | null;
}

export interface PluginPreferences {
  auto_refresh_sec: number;
  show_deepseek: boolean;
}

export interface PetConfig {
  name: string;
  width_px: number;
  display_mode: "antigravity" | "desktop" | "hidden";
  anchor: "top-right" | "bottom-right" | "bottom-left" | "top-left";
  offset_x: number;
  offset_y: number;
  quota_enabled: boolean;
  work_status_enabled: boolean;
  chatter_enabled: boolean;
  patrol_enabled?: boolean;
  snap_to_bottom?: boolean;
  always_on_top?: boolean;
  pinned: boolean;
  sleeping: boolean;
  show_name_on_hover: boolean;
  persona: string;
}

export interface WorkStatus {
  status: string;
  event?: string;
  model?: string;
  message?: string;
  ts: number;
}

export interface QuotaEnvelope {
  snapshot: QuotaSnapshot | null;
  history: HistoryPoint[];
  preferences: PluginPreferences;
  pet_config?: PetConfig;
  work_status?: WorkStatus;
  overlay_running?: boolean;
  overlay_available?: boolean;
  needs_refresh?: boolean;
  agy_installed?: boolean;
  requested_action?: PetAction;
  requested_message?: string;
}

export function applyTheme(ctx: McpUiHostContext | undefined): void {
  if (!ctx) return;
  if (ctx.theme) {
    applyDocumentTheme(ctx.theme);
    document.documentElement.dataset.theme = ctx.theme;
  }
  if (ctx.styles?.variables) {
    applyHostStyleVariables(ctx.styles.variables);
  }
}

export function escapeHtml(str: unknown): string {
  return String(str ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

export function pctTone(pct: number | null): "ok" | "warn" | "crit" | "muted" {
  if (pct === null || Number.isNaN(pct)) return "muted";
  if (pct < 20) return "crit";
  if (pct < 50) return "warn";
  return "ok";
}

export function healthBadgeLabel(health: AntigravityQuota["health"] | undefined): { text: string; tone: string } {
  if (health === "healthy") return { text: "配额充足", tone: "ok" };
  if (health === "warning") return { text: "配额过半", tone: "warn" };
  if (health === "critical") return { text: "配额告急", tone: "crit" };
  return { text: "待同步", tone: "muted" };
}

export function renderBucketRow(b: QuotaBucket, compact = false): string {
  const pct = b.remaining_pct;
  const pctText = typeof pct === "number" ? `${pct.toFixed(pct % 1 === 0 ? 0 : 1)}%` : "--";
  const widthPct = typeof pct === "number" ? Math.max(0, Math.min(100, pct)) : 0;
  const tone = pctTone(pct);
  const resetMeta = [b.reset_countdown, b.reset_local ? `(${b.reset_local})` : ""]
    .filter(Boolean)
    .join(" ");

  return `
    <div class="gc-bucket ${compact ? "is-compact" : ""}">
      <div class="gc-bucket-top">
        <span class="gc-bucket-name">${escapeHtml(b.label || b.name)}</span>
        <span class="gc-bucket-pct tone-${tone}">${escapeHtml(pctText)}</span>
      </div>
      <div class="gc-bar-track">
        <div class="gc-bar-fill tone-${tone}" style="width:${widthPct}%"></div>
      </div>
      <div class="gc-bucket-sub">${escapeHtml(resetMeta || (pct === 100 ? "满额未使用" : "暂无重置时间"))}</div>
    </div>
  `;
}

export function buildContextSummary(env: QuotaEnvelope): string {
  const snap = env.snapshot;
  if (!snap) return "当前尚未获取 Google AI 订阅额度。";
  const lines: string[] = ["【当前 Google AI / Antigravity 实时订阅额度】"];
  const agy = snap.antigravity;
  if (agy?.available) {
    for (const grp of agy.groups || []) {
      const items = (grp.buckets || []).map((b) => {
        const pct = typeof b.remaining_pct === "number" ? `${b.remaining_pct.toFixed(1)}%` : "未知";
        return `${b.label} ${pct}${b.reset_countdown ? ` (${b.reset_countdown})` : ""}`;
      });
      lines.push(`- ${grp.label}: ${items.join("；")}`);
    }
  } else {
    lines.push(`- 暂不可用：${agy?.error || "未查询"}`);
  }
  const ds = snap.deepseek;
  if (ds && ds.total_balance !== null && ds.total_balance !== undefined) {
    const sym = ds.currency === "USD" ? "$" : "¥";
    lines.push(`【DeepSeek 实时余额】${sym}${ds.total_balance} ${ds.currency || "CNY"} (模型: ${ds.model || "deepseek"})`);
  }
  if (snap.fetched_local) lines.push(`同步时间：${snap.fetched_local}`);
  return lines.join("\n");
}

export function renderHistorySvg(history: HistoryPoint[]): string {
  if (!history || history.length < 2) {
    return `<div class="gc-empty-chart">采样点不足（当前 ${history?.length || 0} 条），随着后续定时/手动刷新将自动绘制配额变化曲线。</div>`;
  }

  const W = 520;
  const H = 136;
  const padL = 34;
  const padR = 14;
  const padT = 14;
  const padB = 24;
  const plotW = W - padL - padR;
  const plotH = H - padT - padB;

  const toX = (i: number) => padL + (i / Math.max(1, history.length - 1)) * plotW;
  const toY = (val: number) => padT + (1 - Math.max(0, Math.min(100, val)) / 100) * plotH;

  const buildPath = (key: "gemini_5h" | "gemini_weekly") => {
    const pts: Array<[number, number]> = [];
    history.forEach((pt, idx) => {
      const v = pt[key];
      if (typeof v === "number") pts.push([toX(idx), toY(v)]);
    });
    if (pts.length === 0) return { line: "", area: "", dots: "" };
    const line = pts.map(([x, y], i) => `${i === 0 ? "M" : "L"}${x.toFixed(1)},${y.toFixed(1)}`).join(" ");
    const area = `${line} L${pts[pts.length - 1][0].toFixed(1)},${(padT + plotH).toFixed(1)} L${pts[0][0].toFixed(1)},${(padT + plotH).toFixed(1)} Z`;
    const last = pts[pts.length - 1];
    const dots = `<circle cx="${last[0].toFixed(1)}" cy="${last[1].toFixed(1)}" r="3.4" />`;
    return { line, area, dots };
  };

  const p5h = buildPath("gemini_5h");
  const pwk = buildPath("gemini_weekly");
  const gridVals = [0, 50, 100];
  const gridLines = gridVals
    .map((v) => {
      const y = toY(v).toFixed(1);
      return `<line x1="${padL}" y1="${y}" x2="${W - padR}" y2="${y}" class="gc-chart-grid" />
        <text x="${padL - 6}" y="${(Number(y) + 3).toFixed(1)}" text-anchor="end" class="gc-chart-axis">${v}%</text>`;
    })
    .join("");

  const firstLbl = history[0]?.time_label || "";
  const midLbl = history[Math.floor(history.length / 2)]?.time_label || "";
  const lastLbl = history[history.length - 1]?.time_label || "";

  return `
    <svg viewBox="0 0 ${W} ${H}" class="gc-chart-svg" role="img" aria-label="配额趋势图">
      <defs>
        <linearGradient id="gcGrad5h" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stop-color="#8b74ff" stop-opacity="0.34"/>
          <stop offset="100%" stop-color="#8b74ff" stop-opacity="0.02"/>
        </linearGradient>
      </defs>
      ${gridLines}
      ${p5h.area ? `<path d="${p5h.area}" fill="url(#gcGrad5h)" />` : ""}
      ${pwk.line ? `<path d="${pwk.line}" fill="none" stroke="#38bdf8" stroke-width="2" stroke-dasharray="4 3" stroke-linecap="round" />` : ""}
      ${p5h.line ? `<path d="${p5h.line}" fill="none" stroke="#8b74ff" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round" />` : ""}
      <g fill="#38bdf8">${pwk.dots}</g>
      <g fill="#8b74ff">${p5h.dots}</g>
      <text x="${padL}" y="${H - 6}" text-anchor="start" class="gc-chart-axis">${escapeHtml(firstLbl)}</text>
      <text x="${padL + plotW / 2}" y="${H - 6}" text-anchor="middle" class="gc-chart-axis">${escapeHtml(midLbl)}</text>
      <text x="${W - padR}" y="${H - 6}" text-anchor="end" class="gc-chart-axis">${escapeHtml(lastLbl)}</text>
    </svg>
  `;
}

export const SHARED_CSS = `
:root {
  --gc-bg: var(--color-background-primary, #f7f7fb);
  --gc-surface: var(--color-background-secondary, #ffffff);
  --gc-surface-2: var(--color-background-tertiary, #f0eff7);
  --gc-text: var(--color-text-primary, #1f1d2e);
  --gc-muted: var(--color-text-secondary, #63607a);
  --gc-subtle: var(--color-text-tertiary, #8a86a3);
  --gc-border: var(--color-border-primary, rgba(112, 102, 178, 0.18));
  --gc-accent: #7c62ff;
  --gc-accent-2: #58b9ff;
  --gc-ok: #16a34a;
  --gc-warn: #d97706;
  --gc-crit: #e11d48;
  --gc-font: var(--font-sans, "Microsoft YaHei UI", "Segoe UI", system-ui, sans-serif);
  --gc-stage-bg: radial-gradient(circle at 50% 35%, rgba(145, 118, 255, 0.18), rgba(92, 184, 255, 0.08) 55%, transparent 78%);
  --gc-bubble-bg: linear-gradient(145deg, rgba(31, 26, 58, 0.94), rgba(49, 38, 86, 0.92));
  --gc-bubble-tail: rgba(41, 32, 72, 0.94);
  --gc-bubble-border: rgba(164, 144, 255, 0.55);
  --gc-bubble-text: #f6f3ff;
}

[data-theme="dark"] {
  --gc-bg: var(--color-background-primary, #13131d);
  --gc-surface: var(--color-background-secondary, #1b1a29);
  --gc-surface-2: var(--color-background-tertiary, #242336);
  --gc-text: var(--color-text-primary, #f0eeff);
  --gc-muted: var(--color-text-secondary, #aba6c9);
  --gc-subtle: var(--color-text-tertiary, #7f7a9e);
  --gc-border: var(--color-border-primary, rgba(165, 148, 255, 0.2));
  --gc-ok: #4ade80;
  --gc-warn: #fbbf24;
  --gc-crit: #fb7185;
  --gc-stage-bg: radial-gradient(circle at 50% 35%, rgba(140, 112, 255, 0.24), rgba(80, 165, 255, 0.08) 58%, transparent 80%);
}

* { box-sizing: border-box; }
html, body {
  margin: 0;
  padding: 0;
  width: 100%;
  min-height: 100%;
  background: var(--gc-bg);
  color: var(--gc-text);
  font-family: var(--gc-font);
  font-size: 13px;
  line-height: 1.45;
  -webkit-font-smoothing: antialiased;
}

.gc-card {
  background: var(--gc-surface);
  border: 1px solid var(--gc-border);
  border-radius: 14px;
  padding: 12px 14px;
}

.gc-pill {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 2px 9px;
  border-radius: 999px;
  font-size: 11px;
  font-weight: 600;
  border: 1px solid transparent;
}
.gc-pill.tone-ok { color: var(--gc-ok); background: color-mix(in srgb, var(--gc-ok) 12%, transparent); border-color: color-mix(in srgb, var(--gc-ok) 28%, transparent); }
.gc-pill.tone-warn { color: var(--gc-warn); background: color-mix(in srgb, var(--gc-warn) 12%, transparent); border-color: color-mix(in srgb, var(--gc-warn) 28%, transparent); }
.gc-pill.tone-crit { color: var(--gc-crit); background: color-mix(in srgb, var(--gc-crit) 12%, transparent); border-color: color-mix(in srgb, var(--gc-crit) 30%, transparent); }
.gc-pill.tone-muted { color: var(--gc-muted); background: var(--gc-surface-2); border-color: var(--gc-border); }

.gc-btn {
  appearance: none;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  padding: 5px 10px;
  border-radius: 8px;
  border: 1px solid var(--gc-border);
  background: var(--gc-surface-2);
  color: var(--gc-text);
  font-family: inherit;
  font-size: 11.5px;
  font-weight: 500;
  cursor: pointer;
  transition: background 0.15s ease, border-color 0.15s ease, transform 0.1s ease;
  white-space: nowrap;
}
.gc-btn:hover:not(:disabled) {
  border-color: color-mix(in srgb, var(--gc-accent) 55%, var(--gc-border));
  background: color-mix(in srgb, var(--gc-accent) 12%, var(--gc-surface-2));
}
.gc-btn:active:not(:disabled) { transform: scale(0.97); }
.gc-btn:disabled { opacity: 0.55; cursor: default; }
.gc-btn.is-primary {
  background: linear-gradient(135deg, #7c62ff, #6382ff);
  border-color: transparent;
  color: #fff;
}
.gc-btn.is-primary:hover:not(:disabled) {
  filter: brightness(1.06);
  background: linear-gradient(135deg, #7c62ff, #6382ff);
}

.gc-bucket { display: grid; gap: 5px; }
.gc-bucket + .gc-bucket { margin-top: 10px; }
.gc-bucket.is-compact + .gc-bucket.is-compact { margin-top: 8px; }
.gc-bucket-top { display: flex; align-items: baseline; justify-content: space-between; gap: 8px; }
.gc-bucket-name { font-size: 12px; font-weight: 600; color: var(--gc-text); }
.gc-bucket-pct { font-size: 14px; font-weight: 700; font-variant-numeric: tabular-nums; }
.gc-bucket-pct.tone-ok { color: var(--gc-ok); }
.gc-bucket-pct.tone-warn { color: var(--gc-warn); }
.gc-bucket-pct.tone-crit { color: var(--gc-crit); }
.gc-bucket-pct.tone-muted { color: var(--gc-muted); }

.gc-bar-track {
  width: 100%;
  height: 7px;
  border-radius: 999px;
  background: color-mix(in srgb, var(--gc-text) 9%, transparent);
  overflow: hidden;
}
.gc-bar-fill {
  height: 100%;
  border-radius: 999px;
  transition: width 0.45s cubic-bezier(0.22, 1, 0.36, 1);
}
.gc-bar-fill.tone-ok { background: linear-gradient(90deg, #7c62ff, #38bdf8); }
.gc-bar-fill.tone-warn { background: linear-gradient(90deg, #f59e0b, #fbbf24); }
.gc-bar-fill.tone-crit { background: linear-gradient(90deg, #e11d48, #fb7185); }
.gc-bar-fill.tone-muted { background: var(--gc-subtle); }

.gc-bucket-sub { font-size: 11px; color: var(--gc-muted); }

.gc-error-box {
  padding: 9px 11px;
  border-radius: 10px;
  background: color-mix(in srgb, var(--gc-crit) 10%, transparent);
  border: 1px solid color-mix(in srgb, var(--gc-crit) 28%, transparent);
  color: var(--gc-text);
  font-size: 11.5px;
  line-height: 1.5;
  word-break: break-word;
}

.gc-model-tags { display: flex; flex-wrap: wrap; gap: 5px; margin-top: 8px; }
.gc-tag {
  font-size: 10.5px;
  padding: 2px 7px;
  border-radius: 6px;
  background: var(--gc-surface-2);
  border: 1px solid var(--gc-border);
  color: var(--gc-muted);
}

.gc-chart-svg { width: 100%; height: auto; display: block; }
.gc-chart-grid { stroke: var(--gc-border); stroke-width: 1; stroke-dasharray: 2 3; }
.gc-chart-axis { fill: var(--gc-subtle); font-size: 10px; font-family: inherit; }
.gc-empty-chart {
  padding: 22px 12px;
  text-align: center;
  font-size: 12px;
  color: var(--gc-muted);
  background: var(--gc-surface-2);
  border-radius: 10px;
}

.gc-toast {
  position: fixed;
  left: 50%;
  bottom: 14px;
  transform: translate(-50%, 10px);
  padding: 6px 12px;
  border-radius: 999px;
  background: rgba(24, 20, 44, 0.92);
  color: #f4f1ff;
  border: 1px solid rgba(164, 144, 255, 0.45);
  font-size: 11.5px;
  opacity: 0;
  pointer-events: none;
  transition: opacity 0.2s ease, transform 0.2s ease;
  z-index: 99;
}
.gc-toast.is-open { opacity: 1; transform: translate(-50%, 0); }

@keyframes gcSpin { to { transform: rotate(360deg); } }
.gc-spin { display: inline-block; animation: gcSpin 0.9s linear infinite; }
`;

export function showToast(msg: string): void {
  let el = document.getElementById("gc-toast") as HTMLDivElement | null;
  if (!el) {
    el = document.createElement("div");
    el.id = "gc-toast";
    el.className = "gc-toast";
    document.body.appendChild(el);
  }
  el.textContent = msg;
  el.classList.add("is-open");
  window.clearTimeout((el as unknown as { _t?: number })._t);
  (el as unknown as { _t?: number })._t = window.setTimeout(() => {
    el?.classList.remove("is-open");
  }, 2400);
}
