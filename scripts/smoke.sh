#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
pid=""
cleanup() {
    if [[ -n "$pid" ]]; then kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; fi
    rm -rf "$tmp"
}
trap cleanup EXIT
export ASPNETCORE_ENVIRONMENT=Development
export ALIVE_ERP_OPERATOR_PASSWORD="synthetic-smoke-password-not-a-secret"
export ALIVE_ERP_DATA_DIR="$tmp/data"
port=5189
base="http://127.0.0.1:$port"
dotnet src/AliveErp.Web/bin/Release/net10.0/AliveErp.Web.dll --urls "$base" --contentRoot "$PWD/src/AliveErp.Web" > "$tmp/server.log" 2>&1 &
pid=$!
ready=0
for _ in $(seq 1 45); do
    if curl -fsS "$base/" > "$tmp/public.html" 2>/dev/null; then ready=1; break; fi
    if ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 1
done
if [[ "$ready" != 1 ]]; then cat "$tmp/server.log"; exit 1; fi
status() { curl -sS -o "$tmp/body" -w '%{http_code}' "$@"; }
check() { if [[ "$1" != "$2" ]]; then echo "Expected $2, got $1"; cat "$tmp/body"; exit 1; fi; }
csrf() {
    python3 - "$1" <<'PY'
import sys
from html.parser import HTMLParser
class Token(HTMLParser):
    token = None
    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        if tag == "input" and a.get("name") == "__RequestVerificationToken":
            self.token = a.get("value")
p = Token()
with open(sys.argv[1], encoding="utf-8") as f:
    p.feed(f.read())
if not p.token:
    raise SystemExit("No antiforgery token")
print(p.token)
PY
}
check "$(status "$base/workspace")" 302
check "$(status -X POST "$base/workspace/save")" 302
curl -fsS -c "$tmp/cookies" -b "$tmp/cookies" "$base/login" > "$tmp/login.html"
token=$(csrf "$tmp/login.html")
check "$(status -c "$tmp/cookies" -b "$tmp/cookies" --data-urlencode "__RequestVerificationToken=$token" \
    --data-urlencode "password=$ALIVE_ERP_OPERATOR_PASSWORD" "$base/session/login")" 302
check "$(status -b "$tmp/cookies" -X POST "$base/workspace/save")" 400
curl -fsS -c "$tmp/cookies" -b "$tmp/cookies" "$base/workspace/new/identity" > "$tmp/editor.html"
token=$(csrf "$tmp/editor.html")
check "$(status -b "$tmp/cookies" --data-urlencode "__RequestVerificationToken=$token" \
    -d 'revision=0&kind=identity&status=Constituting&disclosure=Public' \
    --data-urlencode 'title=Synthetic smoke institution' --data-urlencode 'detail=Example purpose' \
    --data-urlencode 'extra=Open by design' --data-urlencode 'evidence=synthetic evidence' \
    --data-urlencode 'reason=synthetic creation' --data-urlencode 'privateNote=PRIVATE_SMOKE_SENTINEL' \
    "$base/workspace/save")" 302
curl -fsS "$base/api/public/ledger" > "$tmp/public.json"
curl -fsS "$base/" > "$tmp/public.html"
curl -fsS -b "$tmp/cookies" "$base/workspace" > "$tmp/workspace.html"
grep -Fq 'Synthetic smoke institution' "$tmp/public.json"
grep -Fq 'Synthetic smoke institution' "$tmp/public.html"
grep -Fq 'PRIVATE_SMOKE_SENTINEL' "$tmp/workspace.html"
if grep -Fq 'PRIVATE_SMOKE_SENTINEL' "$tmp/public.json" "$tmp/public.html"; then
    echo "Private note leaked"; exit 1
fi
id=$(python3 - "$tmp/public.json" <<'PY'
import json,sys
with open(sys.argv[1]) as f: print(json.load(f)["snapshot"]["current"][0]["id"])
PY
)
curl -fsS -c "$tmp/cookies" -b "$tmp/cookies" "$base/workspace/edit/$id" > "$tmp/editor.html"
token=$(csrf "$tmp/editor.html")
check "$(status -b "$tmp/cookies" --data-urlencode "__RequestVerificationToken=$token" \
    -d 'revision=1&kind=identity&status=Constituting&disclosure=Public' \
    --data-urlencode "id=$id" --data-urlencode 'title=Synthetic corrected institution' \
    --data-urlencode 'detail=Example purpose' --data-urlencode 'extra=Open by design' \
    --data-urlencode 'evidence=synthetic correction evidence' --data-urlencode 'reason=synthetic correction' \
    "$base/workspace/save")" 302
curl -fsS "$base/api/public/ledger" > "$tmp/public.json"
python3 - "$tmp/public.json" <<'PY'
import json,sys
with open(sys.argv[1]) as f: doc=json.load(f)
assert not doc["demo"]
s=doc["snapshot"]
assert len(s["current"]) == 1 and len(s["history"]) == 2
assert s["current"][0]["revision"] == 2
assert s["current"][0]["title"] == "Synthetic corrected institution"
assert s["history"][0]["title"] == "Synthetic smoke institution"
assert "PRIVATE_SMOKE_SENTINEL" not in str(doc)
PY
check "$(status -b "$tmp/cookies" --data-urlencode "__RequestVerificationToken=$token" \
    -d 'revision=1&kind=identity&status=Constituting&disclosure=Public' \
    --data-urlencode "id=$id" --data-urlencode 'title=Stale update' \
    --data-urlencode 'detail=Purpose' --data-urlencode 'extra=Principles' \
    --data-urlencode 'evidence=synthetic' --data-urlencode 'reason=synthetic' \
    "$base/workspace/save")" 400
check "$(status "$base/App_Data/institution/journal.json")" 404
echo "PASS: public HTML/JSON, authenticated workspace, antiforgery, correction, stale revision, and protected fields."
