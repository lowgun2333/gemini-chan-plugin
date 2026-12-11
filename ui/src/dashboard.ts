import { App } from "@modelcontextprotocol/ext-apps";
import { GeminiPetStage, PET_STAGE_CSS, type PetAction } from "./pet-stage.js";
import {
  applyTheme,
  escapeHtml,
  healthBadgeLabel,
  renderBucketRow,
  renderHistorySvg,
  SHARED_CSS,
  showToast,
  type PetConfig,
  type QuotaEnvelope,
} from "./shared.js";

const DEFAULT_PET_CFG: PetConfig = {
  name: "Gemini娘",
  width_px: 175,
  display_mode: "antigravity",
  anchor: "bottom-right",
  offset_x: 28,
  offset_y: 24,
  quota_enabled: true,
  work_status_enabled: true,
  chatter_enabled: true,
  patrol_enabled: true,
  snap_to_bottom: false,
  always_on_top: true,
  pinned: false,
  sleeping: false,
  show_name_on_hover: true,
  persona: "傲娇又靠谱的星光猫耳助手，说话自然简短（20字以内），常关心主人写代码别太累。",
};

const DASHBOARD_CSS = `
${SHARED_CSS}
${PET_STAGE_CSS}
body {
  padding: 18px 22px 28px;
}
.db-shell {
  max-width: 1120px;
  margin: 0 auto;
  display: grid;
  gap: 14px;
}
.db-topbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}
.db-brand {
  display: flex;
  align-items: center;
  gap: 10px;
}
.db-brand-icon {
  width: 34px;
  height: 34px;
  border-radius: 11px;
  display: grid;
  place-items: center;
  font-size: 17px;
  color: #fff;
  background: linear-gradient(135deg, #7c62ff, #4ea8ff);
  box-shadow: 0 6px 18px rgba(124, 98, 255, 0.32);
}
.db-brand h1 {
  margin: 0;
  font-size: 17.5px;
  font-weight: 700;
  letter-spacing: -0.01em;
}
.db-brand-sub {
  font-size: 11.5px;
  color: var(--gc-muted);
}
.db-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 7px;
}
.db-tabs {
  display: inline-flex;
  gap: 4px;
  padding: 4px;
  border-radius: 11px;
  background: var(--gc-surface);
  border: 1px solid var(--gc-border);
  width: fit-content;
}
.db-tab {
  appearance: none;
  border: none;
  background: transparent;
  color: var(--gc-muted);
  font-family: inherit;
  font-size: 12.5px;
  font-weight: 600;
  padding: 6px 14px;
  border-radius: 8px;
  cursor: pointer;
  transition: background 0.15s ease, color 0.15s ease;
}
.db-tab:hover { color: var(--gc-text); }
.db-tab.is-active {
  background: linear-gradient(135deg, rgba(124, 98, 255, 0.16), rgba(78, 168, 255, 0.14));
  color: var(--gc-accent);
}
.db-main {
  display: grid;
  grid-template-columns: 310px minmax(0, 1fr);
  gap: 16px;
  align-items: start;
}
@media (max-width: 820px) {
  .db-main { grid-template-columns: minmax(0, 1fr); }
}
.db-stage-panel {
  background: var(--gc-stage-bg), var(--gc-surface);
  border: 1px solid var(--gc-border);
  border-radius: 16px;
  padding: 14px 12px 14px;
  display: grid;
  gap: 10px;
  justify-items: center;
}
.db-stage-mount { width: 100%; }
.db-hint {
  font-size: 11px;
  color: var(--gc-subtle);
  text-align: center;
}
.db-pose-grid {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 5px;
  width: 100%;
}
.db-overlay-bar {
  width: 100%;
  padding-top: 10px;
  border-top: 1px dashed var(--gc-border);
  display: grid;
  gap: 7px;
}
.db-overlay-status {
  display: flex;
  align-items: center;
  justify-content: space-between;
  font-size: 12px;
}
.db-overlay-btns {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 6px;
}
.db-right { display: grid; gap: 14px; }
.db-view[hidden] { display: none; }

/* dsh-pet style config form */
.cfg-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 11px 14px;
}
@media (max-width: 620px) {
  .cfg-grid { grid-template-columns: minmax(0, 1fr); }
}
.cfg-field { display: grid; gap: 5px; }
.cfg-field.is-full { grid-column: 1 / -1; }
.cfg-label {
  font-size: 11.5px;
  font-weight: 600;
  color: var(--gc-muted);
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.cfg-input, .cfg-select, .cfg-textarea {
  width: 100%;
  padding: 6px 9px;
  border-radius: 8px;
  border: 1px solid var(--gc-border);
  background: var(--gc-surface-2);
  color: var(--gc-text);
  font-family: inherit;
  font-size: 12.5px;
  outline: none;
}
.cfg-input:focus, .cfg-select:focus, .cfg-textarea:focus {
  border-color: var(--gc-accent);
}
.cfg-textarea {
  resize: vertical;
  min-height: 62px;
  line-height: 1.5;
}
.cfg-checks {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
  gap: 8px 12px;
  padding: 10px 12px;
  border-radius: 10px;
  background: var(--gc-surface-2);
  border: 1px solid var(--gc-border);
}
.cfg-check {
  display: flex;
  align-items: center;
  gap: 7px;
  font-size: 12px;
  color: var(--gc-text);
  cursor: pointer;
  user-select: none;
}
.cfg-check input { accent-color: var(--gc-accent); width: 14px; height: 14px; cursor: pointer; }
.cfg-foot {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-top: 12px;
  padding-top: 10px;
  border-top: 1px dashed var(--gc-border);
}
.db-groups-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
  gap: 14px;
}
.db-card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-bottom: 10px;
}
.db-card-title { font-size: 14px; font-weight: 700; }
.db-card-sub { font-size: 11.5px; color: var(--gc-muted); }
.db-legend { display: flex; align-items: center; gap: 12px; font-size: 11px; color: var(--gc-muted); }
.db-dot { display: inline-block; width: 8px; height: 8px; border-radius: 50%; margin-right: 4px; }
.db-ds-grid { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: 12px; }
.db-ds-amount { font-size: 24px; font-weight: 800; color: var(--gc-accent); font-variant-numeric: tabular-nums; }
.db-ds-pills { display: flex; flex-wrap: wrap; gap: 8px; font-size: 12px; color: var(--gc-muted); }
.db-note { font-size: 11.5px; color: var(--gc-subtle); line-height: 1.55; }
`;

const styleEl = document.createElement("style");
styleEl.textContent = DASHBOARD_CSS;
document.head.appendChild(styleEl);

const appRoot = document.getElementById("app")!;
appRoot.innerHTML = `
  <div class="db-shell">
    <div class="db-topbar">
      <div class="db-brand">
        <div class="db-brand-icon">✦</div>
        <div>
          <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap">
            <h1>Gemini娘 · 桌宠配置与额度中心</h1>
            <span id="db-health" class="gc-pill tone-muted">待同步</span>
            <span id="db-ov-pill" class="gc-pill tone-muted">悬浮宠未启动</span>
          </div>
          <div id="db-sync-meta" class="db-brand-sub">官方 agy CLI 实时额度 · Antigravity 窗口吸附悬浮宠</div>
        </div>
      </div>
      <div class="db-actions">
        <button id="db-refresh" class="gc-btn is-primary" type="button">刷新额度</button>
        <button id="db-link-credits" class="gc-btn" type="button">AI Credits</button>
        <button id="db-link-pricing" class="gc-btn" type="button">套餐说明</button>
        <button id="db-link-aistudio" class="gc-btn" type="button">AI Studio</button>
      </div>
    </div>

    <div class="db-tabs" role="tablist">
      <button id="tab-quota" class="db-tab is-active" type="button">✦ 订阅额度总览</button>
      <button id="tab-pet" class="db-tab" type="button">🐾 悬浮桌宠配置</button>
    </div>

    <div class="db-main">
      <div class="db-stage-panel">
        <div id="db-stage-mount" class="db-stage-mount"></div>
        <div class="db-hint">轻抚猫耳 · 戳脸蛋 · 点右手击掌（操作也可同步到悬浮宠）</div>
        <div class="db-pose-grid">
          <button class="gc-btn db-pose-btn" data-pose="idle" type="button">待机</button>
          <button class="gc-btn db-pose-btn" data-pose="wink" type="button">✦ 眨眼</button>
          <button class="gc-btn db-pose-btn" data-pose="wave" type="button">♪ 招手</button>
          <button class="gc-btn db-pose-btn" data-pose="sigh" type="button">… 叹气</button>
          <button class="gc-btn db-pose-btn" data-pose="angry" type="button">💢 傲娇</button>
        </div>

        <div class="db-overlay-bar">
          <div class="db-overlay-status">
            <span style="font-weight:600">Antigravity 悬浮宠</span>
            <span id="db-ov-state-text" class="db-card-sub">检测中...</span>
          </div>
          <div class="db-overlay-btns">
            <button id="btn-ov-start" class="gc-btn is-primary" type="button">启动 / 显示</button>
            <button id="btn-ov-stop" class="gc-btn" type="button">关闭悬浮宠</button>
            <button id="btn-ov-quota" class="gc-btn" type="button">弹出额度卡</button>
            <button id="btn-ov-work" class="gc-btn" type="button">测试工作联动</button>
          </div>
        </div>
      </div>

      <div class="db-right">
        <!-- View 1: Quota Overview -->
        <div id="view-quota" class="db-view" style="display:grid;gap:14px">
          <div id="db-groups" class="db-groups-grid">
            <div class="gc-card"><div class="db-card-sub">正在通过官方 <code>agy usage --json</code> 获取各模型组实时订阅额度...</div></div>
          </div>

          <div class="gc-card">
            <div class="db-card-head">
              <div>
                <div class="db-card-title">Gemini 配额变化趋势</div>
                <div class="db-legend" style="margin-top:3px">
                  <span><i class="db-dot" style="background:#8b74ff"></i>5 小时剩余</span>
                  <span><i class="db-dot" style="background:#38bdf8"></i>每周剩余</span>
                </div>
              </div>
              <button id="db-clear-history" class="gc-btn" type="button">清空记录</button>
            </div>
            <div id="db-chart"></div>
          </div>

          <div id="db-ds-card" class="gc-card">
            <div class="db-card-head">
              <div class="db-card-title">DeepSeek 对话余额（实时）</div>
              <span id="db-ds-model" class="gc-pill tone-muted">--</span>
            </div>
            <div id="db-ds-body"><div class="db-card-sub">等待同步...</div></div>
          </div>

          <div id="db-note-box" class="db-note"></div>
        </div>

        <!-- View 2: dsh-pet style Pet Configuration -->
        <div id="view-pet" class="db-view" hidden>
          <div class="gc-card">
            <div class="db-card-head">
              <div>
                <div class="db-card-title">宠物配置</div>
                <div class="db-card-sub">修改后点击「保存并应用」，悬浮宠将在 0.3 秒内实时生效；在屏幕上直接拖动悬浮宠也会同步回这里的偏移量。</div>
              </div>
              <button id="cfg-save-top" class="gc-btn is-primary" type="button">保存并应用</button>
            </div>

            <div class="cfg-grid">
              <label class="cfg-field">
                <span class="cfg-label">名字</span>
                <input id="cfg-name" class="cfg-input" type="text" maxlength="24" value="Gemini娘" />
              </label>

              <label class="cfg-field">
                <span class="cfg-label">
                  <span>大小（宽度 px）</span>
                  <span id="cfg-width-val" style="color:var(--gc-accent)">175px</span>
                </span>
                <input id="cfg-width" type="range" min="90" max="340" step="5" value="175" />
              </label>

              <label class="cfg-field">
                <span class="cfg-label">显示位置</span>
                <select id="cfg-display-mode" class="cfg-select">
                  <option value="antigravity">吸附在 Antigravity 窗口内（推荐）</option>
                  <option value="desktop">全局桌面悬浮</option>
                  <option value="hidden">隐藏（后台待命）</option>
                </select>
              </label>

              <label class="cfg-field">
                <span class="cfg-label">吸附角落</span>
                <select id="cfg-anchor" class="cfg-select">
                  <option value="top-right">右上角（同 dsh-pet 默认）</option>
                  <option value="bottom-right">右下角</option>
                  <option value="bottom-left">左下角</option>
                  <option value="top-left">左上角</option>
                </select>
              </label>

              <label class="cfg-field">
                <span class="cfg-label">水平偏移（px）</span>
                <input id="cfg-ox" class="cfg-input" type="number" min="-400" max="4000" value="28" />
              </label>

              <label class="cfg-field">
                <span class="cfg-label">垂直偏移（px）</span>
                <input id="cfg-oy" class="cfg-input" type="number" min="-400" max="4000" value="24" />
              </label>

              <label class="cfg-field">
                <span class="cfg-label">自动刷新额度频率</span>
                <select id="cfg-auto-refresh" class="cfg-select">
                  <option value="0">仅手动刷新</option>
                  <option value="60">每 1 分钟</option>
                  <option value="180">每 3 分钟</option>
                  <option value="300">每 5 分钟</option>
                  <option value="600">每 10 分钟</option>
                </select>
              </label>

              <div class="cfg-field is-full">
                <span class="cfg-label">功能开关</span>
                <div class="cfg-checks">
                  <label class="cfg-check"><input id="cfg-quota-en" type="checkbox" checked /><span>订阅额度功能</span></label>
                  <label class="cfg-check"><input id="cfg-work-en" type="checkbox" checked /><span>工作状态联动 (Hooks)</span></label>
                  <label class="cfg-check"><input id="cfg-chatter-en" type="checkbox" checked /><span>定时碎碎念</span></label>
                  <label class="cfg-check"><input id="cfg-patrol-en" type="checkbox" checked /><span>自主巡逻散步</span></label>
                  <label class="cfg-check"><input id="cfg-snap-bottom" type="checkbox" /><span>松手重力落回底部</span></label>
                  <label class="cfg-check"><input id="cfg-always-top" type="checkbox" checked /><span>始终置顶</span></label>
                  <label class="cfg-check"><input id="cfg-pinned" type="checkbox" /><span>宠物固定（禁止拖拽）</span></label>
                  <label class="cfg-check"><input id="cfg-hover-name" type="checkbox" checked /><span>悬浮显示名字</span></label>
                  <label class="cfg-check"><input id="cfg-sleeping" type="checkbox" /><span>睡觉模式（免打扰）</span></label>
                  <label class="cfg-check"><input id="cfg-show-ds" type="checkbox" checked /><span>显示 DeepSeek 余额</span></label>
                </div>
              </div>

              <label class="cfg-field is-full">
                <span class="cfg-label">人设备注</span>
                <textarea id="cfg-persona" class="cfg-textarea" placeholder="自定义角色口吻与性格说明..."></textarea>
              </label>
            </div>

            <div class="cfg-foot">
              <span id="cfg-work-last" class="db-card-sub">最近工作状态联动：等待触发</span>
              <div style="display:flex;gap:8px">
                <button id="cfg-reset" class="gc-btn" type="button">恢复默认</button>
                <button id="cfg-save-bottom" class="gc-btn is-primary" type="button">保存并应用</button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
`;

const healthEl = document.getElementById("db-health")!;
const ovPillEl = document.getElementById("db-ov-pill")!;
const ovStateTextEl = document.getElementById("db-ov-state-text")!;
const syncMetaEl = document.getElementById("db-sync-meta")!;
const groupsEl = document.getElementById("db-groups")!;
const chartEl = document.getElementById("db-chart")!;
const dsCardEl = document.getElementById("db-ds-card")!;
const dsModelEl = document.getElementById("db-ds-model")!;
const dsBodyEl = document.getElementById("db-ds-body")!;
const noteBoxEl = document.getElementById("db-note-box")!;
const refreshBtn = document.getElementById("db-refresh") as HTMLButtonElement;

const tabQuotaBtn = document.getElementById("tab-quota") as HTMLButtonElement;
const tabPetBtn = document.getElementById("tab-pet") as HTMLButtonElement;
const viewQuota = document.getElementById("view-quota")!;
const viewPet = document.getElementById("view-pet")!;

// Config form refs
const cfgName = document.getElementById("cfg-name") as HTMLInputElement;
const cfgWidth = document.getElementById("cfg-width") as HTMLInputElement;
const cfgWidthVal = document.getElementById("cfg-width-val")!;
const cfgDisplayMode = document.getElementById("cfg-display-mode") as HTMLSelectElement;
const cfgAnchor = document.getElementById("cfg-anchor") as HTMLSelectElement;
const cfgOx = document.getElementById("cfg-ox") as HTMLInputElement;
const cfgOy = document.getElementById("cfg-oy") as HTMLInputElement;
const cfgAutoRefresh = document.getElementById("cfg-auto-refresh") as HTMLSelectElement;
const cfgQuotaEn = document.getElementById("cfg-quota-en") as HTMLInputElement;
const cfgWorkEn = document.getElementById("cfg-work-en") as HTMLInputElement;
const cfgChatterEn = document.getElementById("cfg-chatter-en") as HTMLInputElement;
const cfgPatrolEn = document.getElementById("cfg-patrol-en") as HTMLInputElement;
const cfgSnapBottom = document.getElementById("cfg-snap-bottom") as HTMLInputElement;
const cfgAlwaysTop = document.getElementById("cfg-always-top") as HTMLInputElement;
const cfgPinned = document.getElementById("cfg-pinned") as HTMLInputElement;
const cfgHoverName = document.getElementById("cfg-hover-name") as HTMLInputElement;
const cfgSleeping = document.getElementById("cfg-sleeping") as HTMLInputElement;
const cfgShowDs = document.getElementById("cfg-show-ds") as HTMLInputElement;
const cfgPersona = document.getElementById("cfg-persona") as HTMLTextAreaElement;
const cfgWorkLast = document.getElementById("cfg-work-last")!;

const petStage = new GeminiPetStage(document.getElementById("db-stage-mount")!, {
  height: 300,
});

const app = new App({ name: "gemini-chan-dashboard", version: "2.0.0" }, {});

let currentEnvelope: QuotaEnvelope | null = null;
let isRefreshing = false;
let autoTimer: number | null = null;
let hasGreeted = false;

function setActiveTab(tab: "quota" | "pet"): void {
  const isQuota = tab === "quota";
  tabQuotaBtn.classList.toggle("is-active", isQuota);
  tabPetBtn.classList.toggle("is-active", !isQuota);
  viewQuota.hidden = !isQuota;
  viewQuota.style.display = isQuota ? "grid" : "none";
  viewPet.hidden = isQuota;
}

tabQuotaBtn.addEventListener("click", () => setActiveTab("quota"));
tabPetBtn.addEventListener("click", () => setActiveTab("pet"));

cfgWidth.addEventListener("input", () => {
  cfgWidthVal.textContent = `${cfgWidth.value}px`;
});

function populatePetConfigForm(cfg: PetConfig, autoRefreshSec: number, showDs: boolean): void {
  cfgName.value = cfg.name || "Gemini娘";
  cfgWidth.value = String(cfg.width_px || 175);
  cfgWidthVal.textContent = `${cfgWidth.value}px`;
  cfgDisplayMode.value = cfg.display_mode || "antigravity";
  cfgAnchor.value = cfg.anchor || "top-right";
  cfgOx.value = String(cfg.offset_x ?? 28);
  cfgOy.value = String(cfg.offset_y ?? 72);
  cfgAutoRefresh.value = String(autoRefreshSec ?? 300);
  cfgQuotaEn.checked = cfg.quota_enabled !== false;
  cfgWorkEn.checked = cfg.work_status_enabled !== false;
  cfgChatterEn.checked = cfg.chatter_enabled !== false;
  cfgPatrolEn.checked = cfg.patrol_enabled !== false;
  cfgSnapBottom.checked = Boolean(cfg.snap_to_bottom);
  cfgAlwaysTop.checked = cfg.always_on_top !== false;
  cfgPinned.checked = Boolean(cfg.pinned);
  cfgHoverName.checked = cfg.show_name_on_hover !== false;
  cfgSleeping.checked = Boolean(cfg.sleeping);
  cfgShowDs.checked = showDs !== false;
  cfgPersona.value = cfg.persona || "";
}

function updateOverlayBadges(running: boolean): void {
  ovPillEl.textContent = running ? "悬浮宠运行中" : "悬浮宠未启动";
  ovPillEl.className = `gc-pill ${running ? "tone-ok" : "tone-muted"}`;
  ovStateTextEl.textContent = running ? "已运行（窗口吸附就绪）" : "未启动";
}

function renderEnvelope(env: QuotaEnvelope, announce = false): void {
  currentEnvelope = env;
  const snap = env.snapshot;
  const prefs = env.preferences || { auto_refresh_sec: 300, show_deepseek: true };
  const petCfg = { ...DEFAULT_PET_CFG, ...(env.pet_config || {}) };

  populatePetConfigForm(petCfg, prefs.auto_refresh_sec, prefs.show_deepseek);
  updateOverlayBadges(Boolean(env.overlay_running));

  if (env.work_status && env.work_status.ts > 0) {
    const tStr = new Date(env.work_status.ts).toLocaleTimeString();
    cfgWorkLast.textContent = `最近工作状态联动：${env.work_status.status} · ${env.work_status.message || ""} (${tStr})`;
  }

  dsCardEl.style.display = prefs.show_deepseek === false ? "none" : "";
  chartEl.innerHTML = renderHistorySvg(env.history || []);

  if (!snap) {
    healthEl.textContent = "同步中";
    healthEl.className = "gc-pill tone-muted";
    syncMetaEl.textContent = "正在通过官方 agy CLI 刷新首次数据...";
  } else {
    const agy = snap.antigravity;
    const badge = healthBadgeLabel(agy?.health);
    healthEl.textContent = badge.text;
    healthEl.className = `gc-pill tone-${badge.tone}`;
    syncMetaEl.textContent = `数据源：${agy?.source || "agy usage --json"} · 上次同步：${snap.fetched_local || "--"}${snap.cached ? "（缓存）" : ""}`;

    if (agy?.available && agy.groups?.length) {
      groupsEl.innerHTML = agy.groups
        .map(
          (g) => `
          <div class="gc-card">
            <div class="db-card-head">
              <div class="db-card-title">${escapeHtml(g.label || g.name)}</div>
              <span class="db-card-sub">${escapeHtml(g.name)}</span>
            </div>
            ${(g.buckets || []).map((b) => renderBucketRow(b, false)).join("")}
            ${
              g.models?.length
                ? `<div class="gc-model-tags">${g.models.map((m) => `<span class="gc-tag">${escapeHtml(m)}</span>`).join("")}</div>`
                : ""
            }
          </div>
        `
        )
        .join("");
    } else {
      groupsEl.innerHTML = `<div class="gc-card"><div class="gc-error-box">${escapeHtml(agy?.error || "暂未能获取 Google AI 订阅额度")}</div></div>`;
    }

    const ds = snap.deepseek;
    dsModelEl.textContent = ds?.model || "DeepSeek";
    if (ds && ds.total_balance !== null && ds.total_balance !== undefined) {
      const sym = ds.currency === "USD" ? "$" : "¥";
      dsBodyEl.innerHTML = `
        <div class="db-ds-grid">
          <div class="db-ds-amount">${escapeHtml(sym + ds.total_balance)} <span style="font-size:13px;font-weight:600;color:var(--gc-muted)">${escapeHtml(ds.currency || "CNY")}</span></div>
          <div class="db-ds-pills">
            <span class="gc-tag">充值余额 ${escapeHtml(sym + (ds.topped_up_balance ?? ds.total_balance))}</span>
            <span class="gc-tag">赠送余额 ${escapeHtml(sym + (ds.granted_balance ?? "0.00"))}</span>
            <span class="gc-tag">状态：${ds.available ? "可用" : "不可用"}</span>
          </div>
        </div>
      `;
    } else {
      dsBodyEl.innerHTML = `<div class="db-card-sub">${escapeHtml(ds?.error || "未获取到 DeepSeek 余额")}</div>`;
    }

    noteBoxEl.textContent = agy?.summary_note
      ? `官方说明：同一模型组内的模型共享 5 小时配额与每周配额，配额消耗与 Token 成本成正比。`
      : "";

    if (announce || !hasGreeted) {
      if (agy) {
        petStage.reactToQuotaHealth(agy.health, agy.pet_comment);
        hasGreeted = true;
      }
    }
  }

  scheduleAutoRefresh(prefs.auto_refresh_sec);
}

function scheduleAutoRefresh(sec: number): void {
  if (autoTimer !== null) {
    window.clearInterval(autoTimer);
    autoTimer = null;
  }
  if (sec && sec >= 60) {
    autoTimer = window.setInterval(() => {
      void refreshQuota(false, false);
    }, sec * 1000);
  }
}

async function refreshQuota(force: boolean, announce = true): Promise<void> {
  if (isRefreshing) return;
  isRefreshing = true;
  refreshBtn.disabled = true;
  refreshBtn.innerHTML = `<span class="gc-spin">↻</span> 查询中...`;
  try {
    const res = await app.callServerTool({
      name: "gemini_chan_app_refresh_quota",
      arguments: { force },
    });
    const sc = (res as { structuredContent?: QuotaEnvelope })?.structuredContent;
    if (sc) {
      renderEnvelope(sc, announce);
      if (force) showToast("已同步最新 Google AI 订阅额度");
    }
  } catch (err) {
    showToast(`刷新失败: ${err instanceof Error ? err.message : String(err)}`);
  } finally {
    isRefreshing = false;
    refreshBtn.disabled = false;
    refreshBtn.textContent = "刷新额度";
  }
}

async function saveAllConfig(): Promise<void> {
  const pet_config: PetConfig = {
    name: cfgName.value.trim() || "Gemini娘",
    width_px: Number(cfgWidth.value) || 175,
    display_mode: cfgDisplayMode.value as PetConfig["display_mode"],
    anchor: cfgAnchor.value as PetConfig["anchor"],
    offset_x: Number(cfgOx.value) || 0,
    offset_y: Number(cfgOy.value) || 0,
    quota_enabled: cfgQuotaEn.checked,
    work_status_enabled: cfgWorkEn.checked,
    chatter_enabled: cfgChatterEn.checked,
    patrol_enabled: cfgPatrolEn.checked,
    snap_to_bottom: cfgSnapBottom.checked,
    always_on_top: cfgAlwaysTop.checked,
    pinned: cfgPinned.checked,
    sleeping: cfgSleeping.checked,
    show_name_on_hover: cfgHoverName.checked,
    persona: cfgPersona.value.trim(),
  };

  try {
    await app.callServerTool({
      name: "gemini_chan_app_state",
      arguments: {
        action: "set_prefs",
        auto_refresh_sec: Number(cfgAutoRefresh.value),
        show_deepseek: cfgShowDs.checked,
      },
    });
    const res = await app.callServerTool({
      name: "gemini_chan_app_state",
      arguments: {
        action: "set_pet_config",
        pet_config,
      },
    });
    const st = (res as { structuredContent?: { pet_config?: PetConfig; preferences?: QuotaEnvelope["preferences"]; overlay_running?: boolean } })
      ?.structuredContent;
    if (currentEnvelope) {
      currentEnvelope = {
        ...currentEnvelope,
        pet_config: st?.pet_config || pet_config,
        preferences: st?.preferences || currentEnvelope.preferences,
        overlay_running: st?.overlay_running ?? currentEnvelope.overlay_running,
      };
      renderEnvelope(currentEnvelope, false);
    }
    petStage.say("配置已保存并实时同步给悬浮宠啦~", "wink", 4000);
    showToast("桌宠配置已保存并实时生效");
  } catch (err) {
    showToast(`保存失败: ${err instanceof Error ? err.message : String(err)}`);
  }
}

async function callOverlay(action: string, extra: Record<string, unknown> = {}): Promise<void> {
  try {
    const res = await app.callServerTool({
      name: "gemini_chan_app_overlay",
      arguments: { action, ...extra },
    });
    const sc = (res as { structuredContent?: { ok?: boolean; running?: boolean; error?: string } })?.structuredContent;
    if (sc && typeof sc.running === "boolean") {
      updateOverlayBadges(sc.running);
      if (currentEnvelope) currentEnvelope.overlay_running = sc.running;
    }
    if (sc && sc.ok === false && sc.error) {
      showToast(sc.error);
    } else if (action === "start") {
      showToast("悬浮宠已启动并吸附至 Antigravity 窗口");
    } else if (action === "stop") {
      showToast("已关闭悬浮宠");
    } else if (action === "show_quota") {
      showToast("已在悬浮宠弹出实时额度卡");
    } else if (action === "test_work") {
      showToast("已发送工作状态联动测试");
    }
  } catch (err) {
    showToast(`控制悬浮宠失败: ${err instanceof Error ? err.message : String(err)}`);
  }
}

refreshBtn.addEventListener("click", () => void refreshQuota(true, true));
document.getElementById("cfg-save-top")?.addEventListener("click", () => void saveAllConfig());
document.getElementById("cfg-save-bottom")?.addEventListener("click", () => void saveAllConfig());
document.getElementById("cfg-reset")?.addEventListener("click", () => {
  populatePetConfigForm(DEFAULT_PET_CFG, 300, true);
  void saveAllConfig();
});

document.getElementById("btn-ov-start")?.addEventListener("click", () => void callOverlay("start"));
document.getElementById("btn-ov-stop")?.addEventListener("click", () => void callOverlay("stop"));
document.getElementById("btn-ov-quota")?.addEventListener("click", () => void callOverlay("show_quota"));
document.getElementById("btn-ov-work")?.addEventListener("click", () => void callOverlay("test_work"));

document.getElementById("db-clear-history")?.addEventListener("click", async () => {
  try {
    await app.callServerTool({
      name: "gemini_chan_app_state",
      arguments: { action: "clear_history" },
    });
    if (currentEnvelope) {
      currentEnvelope = { ...currentEnvelope, history: [] };
      renderEnvelope(currentEnvelope, false);
    }
    showToast("已清空配额趋势记录");
  } catch {
    showToast("清空失败");
  }
});

document.querySelectorAll<HTMLButtonElement>(".db-pose-btn").forEach((btn) => {
  btn.addEventListener("click", () => {
    const pose = btn.dataset.pose as PetAction;
    const lines: Record<PetAction, string> = {
      idle: "待机巡检中~ 有什么需要本小姐帮忙的吗？",
      wink: "星光 Wink 发射！配额监控一切正常~",
      wave: "早安午安晚安！随时点刷新看最新额度哦~",
      sigh: "呼…盯额度也是很费猫耳能量的，记得适当休息呀。",
      angry: "哼！额度快用完的时候可别怪本小姐没提醒你！",
    };
    petStage.say(lines[pose] || "", pose, 4800);
    if (currentEnvelope?.overlay_running) {
      void callOverlay("pose", { pose, message: lines[pose] || "" });
    }
  });
});

document.getElementById("db-link-credits")?.addEventListener("click", () => {
  const url = currentEnvelope?.snapshot?.antigravity?.account_url || "https://one.google.com/ai/credits";
  void app.openLink({ url });
});
document.getElementById("db-link-pricing")?.addEventListener("click", () => {
  const url = currentEnvelope?.snapshot?.antigravity?.pricing_url || "https://antigravity.google/pricing/";
  void app.openLink({ url });
});
document.getElementById("db-link-aistudio")?.addEventListener("click", () => {
  const url = currentEnvelope?.snapshot?.antigravity?.aistudio_url || "https://aistudio.google.com/usage";
  void app.openLink({ url });
});

app.ontoolresult = (result) => {
  const sc = (result as { structuredContent?: QuotaEnvelope })?.structuredContent;
  if (sc) {
    renderEnvelope(sc, false);
    if (sc.needs_refresh) {
      void refreshQuota(false, !sc.snapshot);
    }
  }
};

app.onhostcontextchanged = (ctx) => {
  applyTheme(ctx);
};

async function boot(): Promise<void> {
  await app.connect();
  applyTheme(app.getHostContext());
  if (!currentEnvelope) {
    petStage.say("欢迎来到星光配额与桌宠控制台！正在同步你的 Google AI 订阅额度...", "wave", 4800);
    void refreshQuota(false, true);
  }
}

void boot();
