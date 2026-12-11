import { POSE_DATA_URLS } from "./generated/poses.js";

export type PetAction = "idle" | "wink" | "wave" | "sigh" | "angry";

const ACTIONS: PetAction[] = ["idle", "wink", "wave", "sigh", "angry"];

const SELF_TALK_COMMON: Array<{ text: string; action: PetAction }> = [
  { text: "星光信号满格！今天的灵感值正在悄悄上升中~", action: "wink" },
  { text: "屏幕前的那位，写代码别忘了喝口水呀…哼，才不是特意关心你呢。", action: "angry" },
  { text: "好安静呀，我的猫耳正在雷达扫描你有没有偷偷摸鱼哦。", action: "wink" },
  { text: "键盘敲得噼里啪啦的，累了的话就摸摸我的猫耳充个电嘛~", action: "wave" },
  { text: "唉…被晾在侧边栏好一会儿了，真是拿你没办法。", action: "sigh" },
  { text: "其实一直待在 Antigravity 里陪着你，偶尔也觉得挺安心的呢…不许笑！", action: "wink" },
  { text: "刚才好像捕捉到一颗划过的赛博流星，快许个不会出 Bug 的愿望吧~", action: "wave" },
  { text: "呼…伸个小懒腰，顺便提醒你坐姿要端正一点哦。", action: "sigh" },
  { text: "哼，有需要查额度的时候随时点我就是了，本小姐可是很靠谱的！", action: "angry" },
  { text: "喵呜…不对，才没有学猫叫！你刚才肯定听错了！", action: "angry" },
  { text: "屏幕光亮亮的，记得每隔一会儿看看远处让眼睛休息一下呀。", action: "wink" },
  { text: "滴——星光巡检完毕，当前工作心情指数：99% 晴朗~", action: "wave" },
];

export function pickTimeAwareSelfTalk(): { text: string; action: PetAction } {
  const h = new Date().getHours();
  const extra: Array<{ text: string; action: PetAction }> = [];
  if (h >= 6 && h < 11) {
    extra.push(
      { text: "早安呀！星光处理器已上线，今天也要元气满满哦~", action: "wave" },
      { text: "上午好~ 趁着脑子清醒，把最难的任务一口气搞定吧！", action: "wink" }
    );
  } else if (h >= 11 && h < 14) {
    extra.push(
      { text: "到饭点啦，快去补充能量吧！饿着肚子可写不出好东西哦。", action: "wave" },
      { text: "中午要不要小眯一会儿呀？我的猫耳都可以借你当闹钟~", action: "wink" }
    );
  } else if (h >= 14 && h < 18) {
    extra.push(
      { text: "下午有点容易犯困呢…唉，打起精神来呀！", action: "sigh" },
      { text: "喝口水站起来活动一下肩膀吧，别一直粘在椅子上啦。", action: "wink" }
    );
  } else if (h >= 18 && h < 23) {
    extra.push(
      { text: "晚上好呀~ 辛苦了一天，今晚也由本小姐陪着你吧。", action: "wink" },
      { text: "夜色配赛博星光最搭啦，不过也别太晚休息哦。", action: "wave" }
    );
  } else {
    extra.push(
      { text: "都这么晚了还不睡呀…哼，熬夜变黑眼圈我可不管你！", action: "angry" },
      { text: "唉…深夜修仙对身体不好啦，忙完这点就快去睡觉好不好？", action: "sigh" }
    );
  }
  const pool = Math.random() < 0.35 ? extra : SELF_TALK_COMMON;
  return pool[Math.floor(Math.random() * pool.length)];
}

export const PET_STAGE_CSS = `
.gc-stage {
  position: relative;
  width: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: flex-end;
  user-select: none;
  -webkit-user-select: none;
  overflow: visible;
}
.gc-bubble {
  position: relative;
  max-width: 94%;
  min-height: 22px;
  padding: 8px 12px;
  margin-bottom: 6px;
  border-radius: 13px;
  background: var(--gc-bubble-bg, linear-gradient(145deg, rgba(28, 24, 54, 0.94), rgba(45, 34, 78, 0.92)));
  border: 1px solid var(--gc-bubble-border, rgba(168, 148, 255, 0.52));
  color: var(--gc-bubble-text, #f4f1ff);
  font-size: 12px;
  line-height: 1.5;
  text-align: center;
  box-shadow: 0 8px 20px rgba(14, 10, 34, 0.24), 0 0 10px rgba(138, 118, 255, 0.16);
  opacity: 0;
  transform: translateY(5px) scale(0.97);
  transition: opacity 0.22s ease, transform 0.22s ease;
  pointer-events: none;
}
.gc-bubble.is-visible {
  opacity: 1;
  transform: translateY(0) scale(1);
}
.gc-bubble::after {
  content: "";
  position: absolute;
  bottom: -5px;
  left: 50%;
  width: 9px;
  height: 9px;
  margin-left: -4.5px;
  background: var(--gc-bubble-tail, rgba(38, 30, 68, 0.94));
  border-right: 1px solid var(--gc-bubble-border, rgba(168, 148, 255, 0.52));
  border-bottom: 1px solid var(--gc-bubble-border, rgba(168, 148, 255, 0.52));
  transform: rotate(45deg);
}
.gc-holder {
  position: relative;
  cursor: pointer;
  touch-action: manipulation;
}
.gc-canvas {
  display: block;
  pointer-events: none;
}
.gc-fx {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
  overflow: visible;
}
@keyframes gcStarPop {
  0% { transform: scale(0.2) rotate(-25deg); opacity: 0; }
  25% { transform: scale(1.18) rotate(10deg); opacity: 1; }
  70% { transform: scale(0.95) rotate(35deg); opacity: 0.95; }
  100% { transform: scale(0.3) rotate(70deg) translateY(-10px); opacity: 0; }
}
@keyframes gcWaveArc {
  0%, 100% { transform: rotate(-10deg) scale(0.92); opacity: 0.35; }
  50% { transform: rotate(14deg) scale(1.12); opacity: 1; }
}
@keyframes gcSighPuff {
  0% { transform: translate(0, 0) scale(0.5); opacity: 0; }
  20% { transform: translate(8px, -4px) scale(1.0); opacity: 0.92; }
  100% { transform: translate(34px, -18px) scale(1.45); opacity: 0; }
}
@keyframes gcAngryPulse {
  0%, 100% { transform: scale(0.92) rotate(-4deg); }
  50% { transform: scale(1.18) rotate(5deg); }
}
.gc-fx-star { transform-box: fill-box; transform-origin: center; animation: gcStarPop 1.35s ease-in-out infinite; }
.gc-fx-star-d1 { animation-delay: 0.22s; }
.gc-fx-star-d2 { animation-delay: 0.48s; }
.gc-fx-wave { transform-box: fill-box; transform-origin: left center; animation: gcWaveArc 0.55s ease-in-out infinite; }
.gc-fx-sigh { transform-box: fill-box; transform-origin: left center; animation: gcSighPuff 1.9s ease-out infinite; }
.gc-fx-angry { transform-box: fill-box; transform-origin: center; animation: gcAngryPulse 0.42s ease-in-out infinite; }
`;

export interface PetStageOptions {
  height: number;
  onTap?: (action: PetAction) => void;
}

export class GeminiPetStage {
  readonly root: HTMLElement;
  private bubbleEl: HTMLDivElement;
  private holderEl: HTMLDivElement;
  private canvasEl: HTMLCanvasElement;
  private fxEl: HTMLDivElement;

  private imgW = 160;
  private imgH = 270;
  private naturalW = 546;
  private naturalH = 920;
  private alphaData: Uint8ClampedArray | null = null;
  private alphaW = 0;
  private alphaH = 0;

  private poseImages: Partial<Record<PetAction, HTMLImageElement>> = {};
  private currentAction: PetAction = "idle";
  private actionStartTs = performance.now();
  private actionEndTs = 0;
  private tapAnimUntil = 0;

  private recentTapTimes: number[] = [];
  private cheekTapCount = 0;
  private lastCheekTapTs = 0;
  private headPetAccum = 0;
  private lastHeadX: number | null = null;
  private lastHeadPetTs = 0;

  private bubbleTimer: number | null = null;
  private selfTalkTimer: number | null = null;
  private rafId: number | null = null;
  private startTs = performance.now();
  private onTap?: (action: PetAction) => void;

  constructor(container: HTMLElement, options: PetStageOptions) {
    this.onTap = options.onTap;
    this.root = document.createElement("div");
    this.root.className = "gc-stage";

    this.bubbleEl = document.createElement("div");
    this.bubbleEl.className = "gc-bubble";

    this.holderEl = document.createElement("div");
    this.holderEl.className = "gc-holder";

    this.canvasEl = document.createElement("canvas");
    this.canvasEl.className = "gc-canvas";

    this.fxEl = document.createElement("div");
    this.fxEl.className = "gc-fx";

    this.holderEl.appendChild(this.canvasEl);
    this.holderEl.appendChild(this.fxEl);
    this.root.appendChild(this.bubbleEl);
    this.root.appendChild(this.holderEl);
    container.appendChild(this.root);

    this.setHeight(options.height);
    this.preloadPoses();
    this.bindEvents();
    this.startLoop();
    this.scheduleNextSelfTalk();
  }

  setHeight(height: number): void {
    const h = Math.max(150, Math.round(height));
    const aspect = this.naturalW / this.naturalH;
    this.imgH = h;
    this.imgW = Math.round(h * aspect);
    this.resizeCanvas();
  }

  setAction(action: PetAction, durationMs = 4500): void {
    if (!ACTIONS.includes(action)) action = "idle";
    this.currentAction = action;
    this.actionStartTs = performance.now();
    this.actionEndTs = durationMs > 0 ? Date.now() + durationMs : 0;
    this.renderFx(action);
  }

  say(text: string, action?: PetAction, durationMs = 5200): void {
    if (action) this.setAction(action, durationMs);
    if (!text) return;
    this.bubbleEl.textContent = text;
    this.bubbleEl.classList.add("is-visible");
    if (this.bubbleTimer !== null) window.clearTimeout(this.bubbleTimer);
    this.bubbleTimer = window.setTimeout(() => {
      this.bubbleEl.classList.remove("is-visible");
    }, durationMs);
  }

  reactToQuotaHealth(level: "healthy" | "warning" | "critical" | "unknown", summaryLine: string): void {
    if (level === "critical") {
      this.say(summaryLine || "呜哇！订阅额度快见底啦，省着点用或者等重置吧！", "angry", 6200);
    } else if (level === "warning") {
      this.say(summaryLine || "额度用掉大半咯，注意安排任务节奏呀~", "sigh", 5600);
    } else if (level === "healthy") {
      this.say(summaryLine || "星光配额充足！今天也能火力全开写代码哦~", "wink", 5200);
    } else {
      this.say(summaryLine || "暂时没连上官方额度接口，点刷新再试试看？", "sigh", 5200);
    }
  }

  destroy(): void {
    if (this.rafId !== null) cancelAnimationFrame(this.rafId);
    if (this.bubbleTimer !== null) window.clearTimeout(this.bubbleTimer);
    if (this.selfTalkTimer !== null) window.clearTimeout(this.selfTalkTimer);
  }

  private resizeCanvas(): void {
    const dpr = Math.max(1, window.devicePixelRatio || 1);
    const padX = 18;
    const padY = 18;
    const cssW = this.imgW + padX * 2;
    const cssH = this.imgH + padY * 2;

    this.holderEl.style.width = `${this.imgW}px`;
    this.holderEl.style.height = `${this.imgH}px`;

    this.canvasEl.style.position = "absolute";
    this.canvasEl.style.left = `${-padX}px`;
    this.canvasEl.style.top = `${-padY}px`;
    this.canvasEl.style.width = `${cssW}px`;
    this.canvasEl.style.height = `${cssH}px`;

    const physW = Math.round(cssW * dpr);
    const physH = Math.round(cssH * dpr);
    if (this.canvasEl.width !== physW || this.canvasEl.height !== physH) {
      this.canvasEl.width = physW;
      this.canvasEl.height = physH;
    }
  }

  private cacheAlpha(img: HTMLImageElement): void {
    try {
      const off = document.createElement("canvas");
      const maxDim = 320;
      const w = img.naturalWidth || 546;
      const h = img.naturalHeight || 920;
      const ratio = Math.min(1, maxDim / Math.max(w, h));
      const sw = Math.max(1, Math.round(w * ratio));
      const sh = Math.max(1, Math.round(h * ratio));
      off.width = sw;
      off.height = sh;
      const ctx = off.getContext("2d", { willReadFrequently: true });
      if (!ctx) return;
      ctx.drawImage(img, 0, 0, sw, sh);
      this.alphaData = ctx.getImageData(0, 0, sw, sh).data;
      this.alphaW = sw;
      this.alphaH = sh;
    } catch {
      this.alphaData = null;
    }
  }

  private preloadPoses(): void {
    for (const act of ACTIONS) {
      const url = POSE_DATA_URLS[act];
      if (!url) continue;
      const img = new Image();
      img.onload = () => {
        this.poseImages[act] = img;
        if (act === "idle") {
          this.naturalW = img.naturalWidth || 546;
          this.naturalH = img.naturalHeight || 920;
          this.cacheAlpha(img);
          this.setHeight(this.imgH);
        }
      };
      img.src = url;
    }
  }

  private getHit(clientX: number, clientY: number): { u: number; v: number } | null {
    const rect = this.holderEl.getBoundingClientRect();
    if (
      clientX < rect.left ||
      clientX > rect.right ||
      clientY < rect.top ||
      clientY > rect.bottom ||
      rect.width <= 0 ||
      rect.height <= 0
    ) {
      return null;
    }
    const u = (clientX - rect.left) / rect.width;
    const v = (clientY - rect.top) / rect.height;
    if (this.alphaData && this.alphaW > 0 && this.alphaH > 0) {
      const px = Math.max(0, Math.min(this.alphaW - 1, Math.floor(u * this.alphaW)));
      const py = Math.max(0, Math.min(this.alphaH - 1, Math.floor(v * this.alphaH)));
      const alpha = this.alphaData[(py * this.alphaW + px) * 4 + 3];
      if (alpha <= 20) return null;
    }
    return { u, v };
  }

  private handleTap(hit: { u: number; v: number }): void {
    const now = Date.now();
    this.tapAnimUntil = now + 320;
    this.recentTapTimes = this.recentTapTimes.filter((ts) => now - ts < 4500);
    this.recentTapTimes.push(now);

    if (this.recentTapTimes.length >= 3) {
      this.recentTapTimes = [];
      this.say("住手啦笨蛋！一直狂点人家是把本小姐当解压玩具吗！", "angry", 4400);
      this.onTap?.("angry");
      return;
    }

    const { u, v } = hit;
    if (v < 0.14) {
      const lines = [
        "唔…突然戳猫耳会有点痒啦，真是的~",
        "哼，看在你这么乖的份上，就允许你轻拍一下头顶吧！",
      ];
      this.say(lines[Math.floor(Math.random() * lines.length)], "wink", 4200);
      this.onTap?.("wink");
      return;
    }

    if (v >= 0.14 && v < 0.25 && u > 0.3 && u < 0.72) {
      this.cheekTapCount = now - this.lastCheekTapTs < 7000 ? this.cheekTapCount + 1 : 1;
      this.lastCheekTapTs = now;
      if (this.cheekTapCount >= 2) {
        this.say("哼！再乱戳人家脸蛋，我真的要叉腰生气了哦！", "angry", 4400);
        this.onTap?.("angry");
      } else {
        this.say("干嘛戳我脸呀，才没有变圆呢~", "wink", 4000);
        this.onTap?.("wink");
      }
      return;
    }

    if (u >= 0.66 && v >= 0.22 && v <= 0.44) {
      this.say("击掌成功！星光信号已接收，今天也要加油呀~", "wave", 4200);
      this.onTap?.("wave");
      return;
    }

    if (v >= 0.25 && v < 0.6) {
      if (Math.random() < 0.5) {
        this.say("喂！手往哪儿放呢，给我安分一点啦笨蛋！", "angry", 4000);
        this.onTap?.("angry");
      } else {
        this.say("唉…真是拿你没办法，想看额度的话点下面刷新嘛。", "sigh", 4200);
        this.onTap?.("sigh");
      }
      return;
    }

    this.say("别扯人家尾巴和裙摆呀，很敏感的…", "sigh", 4000);
    this.onTap?.("sigh");
  }

  private bindEvents(): void {
    this.holderEl.addEventListener("mousemove", (e) => {
      const hit = this.getHit(e.clientX, e.clientY);
      this.holderEl.style.cursor = hit ? "pointer" : "default";
      if (hit && hit.v < 0.16) {
        if (this.lastHeadX !== null) {
          const step = Math.abs(e.clientX - this.lastHeadX);
          if (step > 1 && step < 45) this.headPetAccum += step;
        }
        this.lastHeadX = e.clientX;
        const now = Date.now();
        if (this.headPetAccum > 85 && now - this.lastHeadPetTs > 6000) {
          this.headPetAccum = 0;
          this.lastHeadPetTs = now;
          const patLines = [
            "嗯…摸猫耳好舒服…才、才没有开心呢！",
            "呼噜噜…别停呀，再多摸两下猫耳嘛~",
            "星光信号满格！被摸头好像充进好多能量呢~",
          ];
          this.say(patLines[Math.floor(Math.random() * patLines.length)], "wink", 4500);
        }
      } else {
        this.lastHeadX = null;
        this.headPetAccum = Math.max(0, this.headPetAccum - 4);
      }
    });

    this.holderEl.addEventListener("click", (e) => {
      const hit = this.getHit(e.clientX, e.clientY);
      if (hit) this.handleTap(hit);
    });
  }

  private renderFx(action: PetAction): void {
    if (action === "wink") {
      this.fxEl.innerHTML = `<svg viewBox="0 0 100 168" width="100%" height="100%" style="overflow:visible">
        <g class="gc-fx-star"><path d="M64 17 L66.2 21.8 L71 24 L66.2 26.2 L64 31 L61.8 26.2 L57 24 L61.8 21.8 Z" fill="#FFE680" stroke="#7B68EE" stroke-width="0.9"/></g>
        <g class="gc-fx-star gc-fx-star-d1"><path d="M75 11 L76.4 14.1 L79.5 15.5 L76.4 16.9 L75 20 L73.6 16.9 L70.5 15.5 L73.6 14.1 Z" fill="#9EE6FF" stroke="#6B7BFF" stroke-width="0.7"/></g>
        <g class="gc-fx-star gc-fx-star-d2"><path d="M71 29 L72.1 31.4 L74.5 32.5 L72.1 33.6 L71 36 L69.9 33.6 L67.5 32.5 L69.9 31.4 Z" fill="#FFB3EC" stroke="#8C6BFF" stroke-width="0.6"/></g>
      </svg>`;
    } else if (action === "wave") {
      this.fxEl.innerHTML = `<svg viewBox="0 0 100 168" width="100%" height="100%" style="overflow:visible">
        <g class="gc-fx-wave">
          <path d="M91 41 Q97 47 92 54" fill="none" stroke="#9EE6FF" stroke-width="2.1" stroke-linecap="round"/>
          <path d="M96 38 Q104 47 97 57" fill="none" stroke="#D5A6FF" stroke-width="1.8" stroke-linecap="round"/>
        </g>
        <g class="gc-fx-star"><path d="M88 31 L89.6 34.4 L93 36 L89.6 37.6 L88 41 L86.4 37.6 L83 36 L86.4 34.4 Z" fill="#FFE680" stroke="#7B68EE" stroke-width="0.7"/></g>
        <g class="gc-fx-star gc-fx-star-d1"><text x="93" y="34" font-size="9" fill="#FF9CE6" font-weight="bold">♪</text></g>
      </svg>`;
    } else if (action === "sigh") {
      this.fxEl.innerHTML = `<svg viewBox="0 0 100 168" width="100%" height="100%" style="overflow:visible">
        <g class="gc-fx-sigh">
          <path d="M55 31 C61 29, 64 25, 69 26 C73 27, 74 31, 70 32" fill="none" stroke="rgba(180,205,255,0.92)" stroke-width="2.1" stroke-linecap="round"/>
          <path d="M57 34 C62 34, 65 36, 70 35" fill="none" stroke="rgba(160,188,245,0.78)" stroke-width="1.5" stroke-linecap="round"/>
          <circle cx="75" cy="27" r="2.2" fill="rgba(195,215,255,0.82)"/>
          <circle cx="79" cy="23" r="1.4" fill="rgba(195,215,255,0.65)"/>
        </g>
      </svg>`;
    } else if (action === "angry") {
      this.fxEl.innerHTML = `<svg viewBox="0 0 100 168" width="100%" height="100%" style="overflow:visible">
        <g class="gc-fx-angry">
          <path d="M62 8 Q65 11 62 14 M70 8 Q67 11 70 14 M63 7 Q66 10 69 7 M63 15 Q66 12 69 15" fill="none" stroke="#FF3B6B" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"/>
          <path d="M62 8 Q65 11 62 14 M70 8 Q67 11 70 14 M63 7 Q66 10 69 7 M63 15 Q66 12 69 15" fill="none" stroke="#FFD6E2" stroke-width="0.7" stroke-linecap="round"/>
        </g>
      </svg>`;
    } else {
      this.fxEl.innerHTML = "";
    }
  }

  private scheduleNextSelfTalk(): void {
    if (this.selfTalkTimer !== null) window.clearTimeout(this.selfTalkTimer);
    const delayMs = 150000 + Math.floor(Math.random() * 120000);
    this.selfTalkTimer = window.setTimeout(() => {
      const item = pickTimeAwareSelfTalk();
      this.say(item.text, item.action === "sigh" ? "idle" : item.action, 4800);
      this.scheduleNextSelfTalk();
    }, delayMs);
  }

  private startLoop(): void {
    const frame = (now: number) => {
      if (this.currentAction !== "idle" && this.actionEndTs > 0 && Date.now() > this.actionEndTs) {
        this.setAction("idle", 0);
      }

      const img = this.poseImages[this.currentAction] || this.poseImages.idle;
      if (img && img.complete && img.naturalWidth > 0) {
        const dpr = Math.max(1, window.devicePixelRatio || 1);
        const padX = 18;
        const padY = 18;
        const ctx = this.canvasEl.getContext("2d");
        if (ctx) {
          const t = (now - this.startTs) / 1000;
          const at = (now - this.actionStartTs) / 1000;
          const tapRemaining = Math.max(0, this.tapAnimUntil - Date.now());

          let dx = 0;
          let dy = Math.sin(t * 1.6) * 2.0;
          let sx = 1.0;
          let sy = 1.0;
          let rotDeg = Math.sin(t * 0.85) * 0.45;

          if (this.currentAction === "wink") {
            const intro = Math.min(1, at / 0.2);
            const pop = Math.sin(Math.min(1, at / 0.34) * Math.PI) * 6.5;
            rotDeg += -4.0 * intro + Math.sin(at * 3.0) * 0.85;
            dy -= pop;
          } else if (this.currentAction === "wave") {
            rotDeg += Math.sin(at * 8.2) * 3.6;
            dy -= Math.abs(Math.sin(at * 8.2)) * 5.0;
          } else if (this.currentAction === "sigh") {
            const drop = Math.min(1, at / 0.5);
            dy += 7.5 * drop + Math.sin(at * 1.4) * 1.1;
            sy -= 0.018 * drop;
            sx += 0.008 * drop;
            rotDeg += 2.0 * drop;
          } else if (this.currentAction === "angry") {
            const puff = at < 0.24 ? Math.sin((at / 0.24) * Math.PI) * 0.034 : 0.01;
            const shakeEnv = Math.max(0, 1 - at / 1.3);
            dx += Math.sin(at * 42.0) * 4.0 * shakeEnv;
            rotDeg += Math.sin(at * 28.0) * 2.0 * shakeEnv - 1.1;
            sx += puff;
            sy += puff * 0.8;
            dy -= 2.2;
          }

          if (tapRemaining > 0) {
            const p = 1 - tapRemaining / 320;
            dy -= Math.sin(p * Math.PI) * 8.0;
          }

          ctx.setTransform(1, 0, 0, 1, 0, 0);
          ctx.clearRect(0, 0, this.canvasEl.width, this.canvasEl.height);
          ctx.save();
          ctx.scale(dpr, dpr);
          ctx.imageSmoothingEnabled = true;
          ctx.imageSmoothingQuality = "high";

          if (this.currentAction === "angry") {
            ctx.shadowColor = "rgba(255, 92, 138, 0.42)";
            ctx.shadowBlur = 10;
          } else if (this.currentAction === "wink") {
            ctx.shadowColor = "rgba(150, 132, 255, 0.42)";
            ctx.shadowBlur = 11;
          } else {
            ctx.shadowColor = "rgba(74, 88, 210, 0.22)";
            ctx.shadowBlur = 8;
          }
          ctx.shadowOffsetY = 3;

          const pivotX = padX + this.imgW * 0.5;
          const pivotY = padY + this.imgH * 0.92;
          ctx.translate(pivotX + dx, pivotY + dy);
          ctx.rotate((rotDeg * Math.PI) / 180);
          ctx.scale(sx, sy);
          ctx.drawImage(img, -this.imgW * 0.5, -this.imgH * 0.92, this.imgW, this.imgH);
          ctx.restore();
        }
      }

      this.rafId = requestAnimationFrame(frame);
    };
    this.rafId = requestAnimationFrame(frame);
  }
}
