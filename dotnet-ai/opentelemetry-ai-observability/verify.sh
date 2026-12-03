#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")"

mode=${1:---offline}
case "$mode" in
    --offline) [[ $# -le 1 ]] ;;
    --jaeger) [[ $# -eq 3 ]] ;;
    --live) [[ $# -eq 5 ]] ;;
    *)
        printf '%s\n' 'Usage: bash verify.sh [--offline | --jaeger QUERY_URL OTLP_URL | --live QUERY_URL OTLP_URL MODEL_ENDPOINT MODEL_ID]' >&2
        exit 2
        ;;
esac

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_NUGET_SIGNATURE_VERIFICATION=true
results=$(mktemp -d "$PWD/results.XXXXXXXX")
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT

printf 'Verification evidence directory: %s\n' "$results"
(
    app="$PWD/src/ObservabilityLab/bin/Release/net10.0/ObservabilityLab.dll"
    dotnet restore OpenTelemetryAiObservability.slnx --locked-mode --configfile NuGet.Config
    dotnet build OpenTelemetryAiObservability.slnx --configuration Release --no-restore

    case "$mode" in
        --offline)
            cp -- src/ObservabilityLab/*.cs src/ObservabilityLab/*.csproj src/ObservabilityLab/packages.lock.json "$scratch/"
            cp -- global.json NuGet.Config "$scratch/"
            (
                cd -- "$scratch"
                dotnet restore ObservabilityLab.csproj --locked-mode --configfile NuGet.Config
                dotnet build ObservabilityLab.csproj --configuration Release --no-restore -p:DefineConstants=DG_SYNTHETIC_CAPTURE_CONTROL
            )
            python3 -E tests/verify_local_signals.py "$results" --app "$app" \
                --capture-control "$scratch/bin/Release/net10.0/ObservabilityLab.dll"
            ;;
        --jaeger)
            python3 -E tests/check_jaeger.py "$results" --app "$app" --query "$2" --otlp "$3"
            ;;
        --live)
            python3 -E tests/check_live.py "$results" --app "$app" --query "$2" --otlp "$3" \
                --model-endpoint "$4" --model-id "$5"
            ;;
    esac
) 2>&1 | tee "$results/verification.log"
