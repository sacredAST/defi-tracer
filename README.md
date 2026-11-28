# CPTrace

A C#/WPF desktop app that tracks status and TVL for DeFi chains and protocols — Ethereum ecosystem, World Chain, and ~hundreds of other networks via [DefiLlama](https://defillama.com)'s public API — with a ModernWpf-themed UI (Light/Dark/System + accent color), user-editable RPC endpoints for chain health checks, and optional HTTP/SOCKS5 proxy support.

See [`wiki/00-INDEX.md`](wiki/00-INDEX.md) for architecture, decisions, and current build status — that folder is the living project memory and should be read/updated every session.

## Running

```
dotnet build CPTrace.sln
dotnet test src/CPTrace.Tests/CPTrace.Tests.csproj
dotnet run --project src/CPTrace.App/CPTrace.App.csproj
```

Requires the .NET 8 SDK and Windows (WPF).

## Project layout

```
src/
  CPTrace.Core/   # models + interfaces
  CPTrace.Data/   # DefiLlama client, RPC health client, proxy/settings/polling
  CPTrace.App/    # WPF UI (Dashboard, Protocols, Settings)
  CPTrace.Tests/  # xunit tests
wiki/             # permanent project memory (architecture, decisions, status, API notes)
```
