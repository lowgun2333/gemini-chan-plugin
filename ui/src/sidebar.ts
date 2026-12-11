import { App } from "@modelcontextprotocol/ext-apps";
import { GeminiPetStage, PET_STAGE_CSS, type PetAction } from "./pet-stage.js";
import {
  applyTheme,
  buildContextSummary,
  escapeHtml,
  healthBadgeLabel,
  renderBucketRow,
  SHARED_CSS,
  showToast,
  type QuotaEnvelope,
} from "./shared.js";

const SIDEBAR_CSS = `
${SHARED_CSS}
${PET_STAGE_CSS}
body {
  padding: 10px;
  overflow-x: hidden;
}
.sb-wrap {
  display: grid;
  gap: 10px;
  width: 100%;
  max-width: 100%;
}
.sb-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
}
.sb-title {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 13.5px;
  font-weight: 700;
}
.sb-star { color: var(--gc-accent); }
.sb-head-actions { display: flex; align-items: center; gap: 5px; }
.sb-stage-card {
  position: relative;
  background: var(--gc-stage-bg), var(--gc-surface);
  border: 1px solid var(--gc-border);
  border-radius: 14px;
  padding: 10px 10px 8px;
  display: grid;
  gap: 6px;
  justify-items: center;
}
.sb-stage-card.is-collapsed .sb-stage-mount,
.sb-stage-card.is-collapsed .sb-pose-bar { display: none; }
.sb-stage-mount { width: 100%; }
.sb-pose-bar {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 5px;
}
.sb-pose-btn {
  padding: 3px 8px;
  font-size: 11px;
  border-radius: 999px;
}
.sb-section-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  margin-bottom: 8px;
}
.sb-section-title {
  font-size: 12px;
  font-weight: 700;
  color: var(--gc-text);
}
.sb-section-meta {
  font-size: 10.5px;
  color: var(--gc-subtle);
}
.sb-group + .sb-group {
  margin-top: 11px;
  padding-top: 10px;
  border-top: 1px dashed var(--gc-border);
}
.sb-group-title {
  font-size: 11.5px;
  font-weight: 600;
  color: var(--gc-muted);
  margin-bottom: 6px;
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.sb-ds-row {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
}
.sb-ds-val {
  font-size: 17px;
  font-weight: 700;
  color: var(--gc-accent);
  font-variant-numeric: tabular-nums;
}
.sb-ds-sub {
  font-size: 11px;
  color: var(--gc-muted);
  margin-top: 3px;
}
.sb-footer-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.sb-footer-actions .gc-btn { flex: 1 1 auto; }
`;

const styleEl = document.createElement("style");
styleEl.textContent = SIDEBAR_CSS;
document.head.appendChild(styleEl);

const appRoot = document.getElementById("app")!;
appRoot.innerHTML = `
  <div class="sb-wrap">
    <div class="sb-header">
      <div class="sb-title">
        <span class="sb-star">✦</span>
        <span>Gemini娘</span>
        <span id="sb-health" class="gc-pill tone-muted">待同步</span>
      </div>
      <div class="sb-head-actions">
        <button id="sb-overlay-btn" class="gc-btn" type="button" title="启动或呼出窗口吸附悬浮宠">悬浮宠</button>
        <button id="sb-toggle-stage" class="gc-btn" type="button" title="折叠或展开立绘">收起</button>
        <button id="sb-refresh" class="gc-btn is-primary" type="button">刷新</button>
      </div>
    </div>

    <div id="sb-stage-card" class="sb-stage-card">
      <div id="sb-stage-mount" class="sb-stage-mount"></div>
      <div class="sb-pose-bar">
        <button class="gc-btn sb-pose-btn" data-pose="wink" type="button">✦ 眨眼</button>
        <button class="gc-btn sb-pose-btn" data-pose="wave" type="button">♪ 招手</button>
        <button class="gc-btn sb-pose-btn" data-pose="sigh" type="button">… 叹气</button>
        <button class="gc-btn sb-pose-btn" data-pose="angry" type="button">💢 傲娇</button>
      </div>
    </div>

    <div class="gc-card">
      <div class="sb-section-head">
        <span class="sb-section-title">Google AI 订阅额度</span>
        <span id="sb-sync-time" class="sb-section-meta">等待同步...</span>
      </div>
      <div id="sb-agy-body">
        <div class="sb-section-meta">正在读取官方配额...</div>
      </div>
    </div>

    <div id="sb-ds-card" class="gc-card">
      <div class="sb-section-head">
        <span class="sb-section-title">DeepSeek 对话余额</span>
        <span id="sb-ds-model" class="sb-section-meta">--</span>
      </div>
      <div id="sb-ds-body">
        <div class="sb-section-meta">等待同步...</div>
      </div>
    </div>

    <div class="sb-footer-actions">
      <button id="sb-attach-ctx" class="gc-btn" type="button" style="display:none">附到当前对话</button>
      <button id="sb-link-credits" class="gc-btn" type="button">AI Credits</button>
      <button id="sb-link-pricing" class="gc-btn" type="button">套餐说明</button>
    </div>
  </div>
`;

const healthEl = document.getElementById("sb-health")!;
const syncTimeEl = document.getElementById("sb-sync-time")!;
const agyBodyEl = document.getElementById("sb-agy-body")!;
const dsCardEl = document.getElementById("sb-ds-card")!;
const dsModelEl = document.getElementById("sb-ds-model")!;
const dsBodyEl = document.getElementById("sb-ds-body")!;
const refreshBtn = document.getElementById("sb-refresh") as HTMLButtonElement;
const overlayBtn = document.getElementById("sb-overlay-btn") as HTMLButtonElement;
const toggleStageBtn = document.getElementById("sb-toggle-stage") as HTMLButtonElement;
const stageCardEl = document.getElementById("sb-stage-card")!;
const attachCtxBtn = document.getElementById("sb-attach-ctx") as HTMLButtonElement;
const linkCreditsBtn = document.getElementById("sb-link-credits") as HTMLButtonElement;
const linkPricingBtn = document.getElementById("sb-link-pricing") as HTMLButtonElement;

const petStage = new GeminiPetStage(document.getElementById("sb-stage-mount")!, {
  height: 220,
});

let currentEnvelope: QuotaEnvelope | null = null;
let isRefreshing = false;
let autoTimer: number | null = null;
let hasGreeted = false;

const app = new App({ name: "gemini-chan-sidebar", version: "1.0.0" }, {});

function renderEnvelope(env: QuotaEnvelope, announce = false): void {
  currentEnvelope = env;
  const snap = env.snapshot;
  const prefs = env.preferences || { auto_refresh_sec: 300, show_deepseek: true };

  dsCardEl.style.display = prefs.show_deepseek === false ? "none" : "";

  if (!snap) {
    healthEl.textContent = "同步中";
    healthEl.className = "gc-pill tone-muted";
    syncTimeEl.textContent = "首次查询中...";
    agyBodyEl.innerHTML = `<div class="sb-section-meta">正在调用官方 <code>agy usage --json</code> 获取实时订阅额度...</div>`;
    dsBodyEl.innerHTML = `<div class="sb-section-meta">正在查询 DeepSeek 余额...</div>`;
  } else {
    const agy = snap.antigravity;
    const badge = healthBadgeLabel(agy?.health);
    healthEl.textContent = badge.text;
    healthEl.className = `gc-pill tone-${badge.tone}`;
    syncTimeEl.textContent = snap.fetched_local ? `更新 ${snap.fetched_local}` : "";

    if (agy?.available && agy.groups?.length) {
      agyBodyEl.innerHTML = agy.groups
        .map(
          (g) => `
          <div class="sb-group">
            <div class="sb-group-title">
              <span>${escapeHtml(g.label || g.name)}</span>
              ${g.models?.length ? `<span class="sb-section-meta">${g.models.length} 个模型</span>` : ""}
            </div>
            ${(g.buckets || []).map((b) => renderBucketRow(b, true)).join("")}
          </div>
        `
        )
        .join("");
    } else {
      agyBodyEl.innerHTML = `<div class="gc-error-box">${escapeHtml(agy?.error || "暂未能获取到 Google AI 订阅额度")}</div>`;
    }

    const ds = snap.deepseek;
    dsModelEl.textContent = ds?.model || "DeepSeek";
    if (ds && ds.total_balance !== null && ds.total_balance !== undefined) {
      const sym = ds.currency === "USD" ? "$" : "¥";
      dsBodyEl.innerHTML = `
        <div class="sb-ds-row">
          <span class="sb-ds-val">${escapeHtml(sym + ds.total_balance)}</span>
          <span class="sb-section-meta">${escapeHtml(ds.currency || "CNY")}</span>
        </div>
        <div class="sb-ds-sub">充值余额 ${escapeHtml(sym + (ds.topped_up_balance ?? ds.total_balance))}${ds.granted_balance && Number(ds.granted_balance) > 0 ? ` · 赠送 ${escapeHtml(sym + ds.granted_balance)}` : ""}</div>
      `;
    } else {
      dsBodyEl.innerHTML = `<div class="sb-ds-sub">${escapeHtml(ds?.error || "未获取到 DeepSeek 余额")}</div>`;
    }

    if (env.requested_message) {
      petStage.say(env.requested_message, env.requested_action || "wink", 5600);
      hasGreeted = true;
    } else if (announce || !hasGreeted) {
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
  refreshBtn.innerHTML = `<span class="gc-spin">↻</span> 查询中`;
  try {
    const res = await app.callServerTool({
      name: "gemini_chan_app_refresh_quota",
      arguments: { force },
    });
    const sc = (res as { structuredContent?: QuotaEnvelope })?.structuredContent;
    if (sc) {
      renderEnvelope(sc, announce);
      if (force) showToast("已刷新最新订阅额度");
    }
  } catch (err) {
    showToast(`刷新失败: ${err instanceof Error ? err.message : String(err)}`);
  } finally {
    isRefreshing = false;
    refreshBtn.disabled = false;
    refreshBtn.textContent = "刷新";
  }
}

refreshBtn.addEventListener("click", () => {
  void refreshQuota(true, true);
});

toggleStageBtn.addEventListener("click", () => {
  const collapsed = stageCardEl.classList.toggle("is-collapsed");
  toggleStageBtn.textContent = collapsed ? "展开" : "收起";
});

overlayBtn.addEventListener("click", async () => {
  try {
    await app.callServerTool({ name: "gemini_chan_app_overlay", arguments: { action: "start" } });
    petStage.say("悬浮宠已吸附到 Antigravity 窗口角落啦~", "wave", 4200);
    showToast("悬浮宠已启动 / 呼出");
  } catch {
    showToast("启动悬浮宠失败");
  }
});

document.querySelectorAll<HTMLButtonElement>(".sb-pose-btn").forEach((btn) => {
  btn.addEventListener("click", () => {
    const pose = btn.dataset.pose as PetAction;
    const lines: Record<PetAction, string> = {
      idle: "待命模式~ 有事随时叫我哦。",
      wink: "星光 Wink 发射！今天代码一遍过~",
      wave: "嗨嗨！本小姐一直在这儿陪你写代码呢~",
      sigh: "唉…写累了记得歇两分钟喝口水呀。",
      angry: "哼！不许光点按钮不干活哦笨蛋！",
    };
    petStage.say(lines[pose] || "", pose, 4600);
  });
});

attachCtxBtn.addEventListener("click", async () => {
  if (!currentEnvelope) return;
  const text = buildContextSummary(currentEnvelope);
  try {
    await app.updateModelContext({
      content: [
        {
          type: "text",
          text,
          _meta: { "com.google.antigravity/ui": { label: "Gemini娘 · 实时额度" } },
        } as unknown as { type: "text"; text: string },
      ],
    });
    petStage.say("已把最新额度摘要塞进你的对话框啦，直接发消息就行~", "wave", 4200);
    showToast("已附加额度摘要到下一条消息");
  } catch {
    showToast("当前视图暂不支持附加到对话");
  }
});

linkCreditsBtn.addEventListener("click", () => {
  const url = currentEnvelope?.snapshot?.antigravity?.account_url || "https://one.google.com/ai/credits";
  void app.openLink({ url });
});

linkPricingBtn.addEventListener("click", () => {
  const url = currentEnvelope?.snapshot?.antigravity?.pricing_url || "https://antigravity.google/pricing/";
  void app.openLink({ url });
});

// Register handlers BEFORE connect()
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
  const caps = app.getHostCapabilities();
  if (caps?.updateModelContext) {
    attachCtxBtn.style.display = "";
  }
  if (!currentEnvelope) {
    petStage.say("星光连接建立中，稍等我查一下最新订阅额度哦~", "wave", 4500);
    void refreshQuota(false, true);
  }
}

void boot();
