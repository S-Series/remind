# Unity MCP local setup

## Installed version

- Official package: [CoplayDev/unity-mcp v10.3.0](https://github.com/CoplayDev/unity-mcp/releases/tag/v10.3.0).
- Unity package and server source commit: `aa5fc638d623f56178d50329d9ad8c541a57fe66`.
- Unity: `6000.3.15f1`, URP: `17.3.0`.
- Server: `%USERPROFILE%/.codex/tools/unity-mcp/v10.3.0/Server`.
- Python dependencies installed from that release's `uv.lock` with `uv sync --frozen --no-dev`.
- Codex user configuration: `%USERPROFILE%/.codex/config.toml`, server `unityMCP`, URL `http://127.0.0.1:8080/mcp`.

The Unity package is an Editor integration. Game and ChartMaker runtime code do not reference it.

## Start and select a project

The local server binds only to `127.0.0.1:8080`. To start the installed server manually:

```powershell
& ./Tools/UnityMcp/Start-UnityMcp.ps1
```

Unity's MCP setting `Auto-Start on Editor Load` is enabled. Opening the Editor connects to the running local server. The package can launch its matching stable server through the configured `uvx` executable when needed. Automatic client configuration rewriting is disabled so existing Codex settings stay under explicit control. No Windows startup task or scheduled task is installed.

After adding the Codex entry, reload Codex's MCP connections, or start a new Codex session if the current session does not discover `unityMCP`.

At the beginning of each MCP client session, read `mcpforunity://instances`, then call `set_active_instance` with the exact project instance ID. Verify `mcpforunity://project/info` before operating. Session selections do not carry over to other clients.

Verified project IDs on this machine:

- Original: `remind@e0e9c8ea6b8fde89`, root `D:/Projects/remind`.
- Isolated: `isolated@1f6faf207bd82579`, root `D:/Projects/remind/Logs/IntegrationBaseline/20261006-cleanup-after/isolated`.

The optional `ui` tool group targets UI Toolkit. ReMind's existing uGUI screens require separate handling.

## Verification, 2026-10-19

Both projects compiled with the pinned package. A separate HTTP MCP client selected each instance explicitly and successfully retrieved project information, Editor state, active Scene, Hierarchy, and Console entries. Both Editors were in batch mode with an empty Scene; no authored Scene was loaded, saved, switched, or played. This verifies API connectivity, not manipulation of an authored Scene or live GUI behavior.

The Editor state resource reported `stale_status` while idle in batch mode; synchronous Hierarchy and Console requests succeeded. No package compile errors occurred. Existing unrelated compiler warnings were returned by Console.

Evidence is in `Logs/UnityMcpInstall/20261019/`: `original-readonly.json`, `isolated-readonly.json`, Unity logs, config preservation checks, and protected Scene/prefab hashes. Temporary verification scripts were removed after the verification Editors exited. Existing user settings were backed up before the Codex change.
