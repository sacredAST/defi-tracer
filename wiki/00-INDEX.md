# CPTrace — llm-wiki

Permanent, in-repo project memory. Read this on every session before making changes; update the relevant file(s) whenever architecture, decisions, or status change. This is separate from any chat-assistant memory system — it lives in the repo so it travels with the code and is visible/editable by the user too.

- [01-ARCHITECTURE.md](01-ARCHITECTURE.md) — solution layout, data flow, why these libraries
- [02-DECISIONS.md](02-DECISIONS.md) — append-only decision log with rationale and date
- [03-STATUS.md](03-STATUS.md) — what's built, in progress, next, known issues — **update at the end of every session**
- [04-API-NOTES.md](04-API-NOTES.md) — DefiLlama endpoints, RPC provider notes, proxy quirks, rate limits

## One-paragraph summary

CPTrace is a C#/WPF desktop app that tracks DeFi chain and protocol status + TVL (Ethereum ecosystem, World Chain, and ~hundreds of others via DefiLlama's public API), with a ModernWpf-themed UI (Light/Dark/System + accent color), user-selectable/editable RPC endpoints for lightweight chain health checks, and optional HTTP/SOCKS5 proxy support for all outbound requests.
