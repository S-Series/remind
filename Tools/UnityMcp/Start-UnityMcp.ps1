$ErrorActionPreference = 'Stop'

$toolRoot = Join-Path $env:USERPROFILE '.codex/tools/unity-mcp/v10.3.0'
$serverExe = Join-Path $toolRoot 'Server/.venv/Scripts/mcp-for-unity.exe'
if (-not (Test-Path -LiteralPath $serverExe)) {
    throw "Pinned Unity MCP server is missing: $serverExe"
}

$listeners = @(Get-NetTCPConnection -LocalPort 8080 -State Listen -ErrorAction SilentlyContinue)
if ($listeners.Count -gt 0) {
    $health = Invoke-RestMethod 'http://127.0.0.1:8080/health' -TimeoutSec 3
    if ($health.status -ne 'healthy') { throw 'Port 8080 is occupied by an unrecognized server.' }
    Write-Output 'Unity MCP is already running at http://127.0.0.1:8080/mcp'
    return
}

$logDirectory = Join-Path $env:USERPROFILE '.codex/tools/unity-mcp/logs'
New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null
$previousTelemetry = $env:UNITY_MCP_DISABLE_TELEMETRY
try {
    $env:UNITY_MCP_DISABLE_TELEMETRY = 'true'
    $server = Start-Process -FilePath $serverExe -ArgumentList '--transport', 'http', '--http-host', '127.0.0.1', '--http-port', '8080' -WorkingDirectory (Join-Path $toolRoot 'Server') -WindowStyle Hidden -RedirectStandardOutput (Join-Path $logDirectory 'server.stdout.log') -RedirectStandardError (Join-Path $logDirectory 'server.stderr.log') -PassThru
    Write-Output "Unity MCP launched, PID $($server.Id), http://127.0.0.1:8080/mcp"
}
finally {
    $env:UNITY_MCP_DISABLE_TELEMETRY = $previousTelemetry
}
