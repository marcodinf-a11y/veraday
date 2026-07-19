#!/usr/bin/env bash
set -euo pipefail

prototype_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
browser_project="$prototype_root/src/Productivity.Feasibility.Browser/Productivity.Feasibility.Browser.csproj"
server_project="$prototype_root/src/Productivity.Feasibility.Server/Productivity.Feasibility.Server.csproj"
publish_root="$prototype_root/.artifacts/browser"

dotnet publish "$browser_project" -c Release -o "$publish_root"
dotnet run --project "$server_project" -c Release --no-launch-profile -- "$publish_root/wwwroot"
