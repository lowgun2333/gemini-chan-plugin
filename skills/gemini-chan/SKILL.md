---
name: gemini-chan
description: >-
  唤出内置伴侣「Gemini娘」并实时查看 Google AI（Antigravity）订阅额度与 DeepSeek 余额。
  当用户询问剩余额度、配额重置时间、订阅状态，或想打开右侧栏/全页的 Gemini 娘看板时使用。
---

# Gemini娘 · 额度看板与伴侣

使用本插件的 MCP 工具为用户的提问提供服务：

1. **用户想在右侧栏唤出 Gemini 娘陪写代码或查看额度**：调用 `gemini_chan_open_sidebar`（可选传入 `action`: `idle` / `wink` / `wave` / `sigh` / `angry` 与 `message` 气泡台词）。
2. **用户想看完整的额度总览与历史曲线**：调用 `gemini_chan_open_dashboard`。
3. **用户只是口头问一下当前 Google AI 订阅剩余额度或 DeepSeek 余额**：调用 `gemini_chan_get_quota` 并用简洁中文汇总剩余百分比与重置倒计时。
