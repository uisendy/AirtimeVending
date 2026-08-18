#!/usr/bin/env sh
set -eu

# Financial/governance guardrails that should fail fast even before compilation.
if grep -R -n -E '(^|[^A-Za-z0-9_])(float|double|decimal)([^A-Za-z0-9_]|$)' src/AirtimeVending.Api --include='*.cs'; then
  echo "Floating/decimal money types are prohibited in the application source." >&2
  exit 1
fi

if grep -R -n -E 'SemaphoreSlim|lock[[:space:]]*\(' src/AirtimeVending.Api --include='*.cs'; then
  echo "Process-local locking must not become the financial idempotency authority." >&2
  exit 1
fi

if [ -e .git ]; then
  if git grep -n -E -- '-----BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY-----'; then
    echo "Private-key material must never be committed." >&2
    exit 1
  fi
else
  echo "Skipping Git-tracked secret scan because this workspace has no .git metadata." >&2
fi

dotnet tool restore
dotnet restore AirtimeVending.slnx
dotnet format AirtimeVending.slnx --verify-no-changes --no-restore
dotnet build AirtimeVending.slnx -c Release --no-restore
dotnet test AirtimeVending.slnx -c Release --no-build --settings coverlet.runsettings --collect:"XPlat Code Coverage"
dotnet list src/AirtimeVending.Api/AirtimeVending.Api.csproj package --vulnerable --include-transitive

if command -v docker >/dev/null 2>&1; then
  docker compose config >/dev/null
fi
