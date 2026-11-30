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


# Exercise the remaining acceptance scenario via real HTTP forms and the public API.
submit() {
    local kind="$1"; shift
    curl -fsS -c "$tmp/cookies" -b "$tmp/cookies" "$base/workspace/new/$kind" > "$tmp/editor.html"
    local token; token=$(csrf "$tmp/editor.html")
    check "$(status -b "$tmp/cookies" --data-urlencode "__RequestVerificationToken=$token" \
        -d "revision=0&kind=$kind" "$@" "$base/workspace/save")" 302
}
submit patrimony -d 'status=Proposed&disclosure=Public&amount=10000' \
    --data-urlencode 'title=Synthetic initial contribution' \
    --data-urlencode 'evidence=synthetic proposal' --data-urlencode 'reason=synthetic proposal registration'
submit initiative -d 'status=Active&disclosure=Public' \
    --data-urlencode 'title=Synthetic Alive ERP initiative' --data-urlencode 'detail=Transparent administration' \
    --data-urlencode 'extra=How can accountability be verified?' \
    --data-urlencode 'evidence=synthetic initiative evidence' --data-urlencode 'reason=synthetic initiative registration'
curl -fsS "$base/api/public/ledger" > "$tmp/public.json"
initiative=$(python3 - "$tmp/public.json" <<'PY'
import json,sys
with open(sys.argv[1]) as f:
    print(next(x["id"] for x in json.load(f)["snapshot"]["current"] if x["kind"]=="initiative"))
PY
)
submit decision -d 'status=Proposed&disclosure=Public' --data-urlencode "related=$initiative" \
    --data-urlencode 'title=Synthetic proposal' --data-urlencode 'detail=Example rationale' \
    --data-urlencode 'evidence=synthetic evidence' --data-urlencode 'reason=synthetic decision registration'
submit contribution -d 'disclosure=Public' --data-urlencode "related=$initiative" \
    --data-urlencode 'title=Synthetic contributor' --data-urlencode 'detail=Technical authorship' \
    --data-urlencode 'extra=Institutional facilitation' \
    --data-urlencode 'evidence=synthetic contribution evidence' --data-urlencode 'reason=synthetic contribution registration'
submit movement -d 'status=Income&disclosure=Restricted&amount=500' \
    --data-urlencode 'title=RESTRICTED_SMOKE_SENTINEL' --data-urlencode 'restrictionReason=Private rationale' \
    --data-urlencode 'evidence=synthetic protected evidence' --data-urlencode 'reason=synthetic protected registration'
curl -fsS "$base/api/public/ledger" > "$tmp/public.json"
curl -fsS "$base/" > "$tmp/public.html"
curl -fsS -b "$tmp/cookies" "$base/workspace" > "$tmp/workspace.html"
grep -Fq 'RESTRICTED_SMOKE_SENTINEL' "$tmp/workspace.html"
if grep -Fq 'RESTRICTED_SMOKE_SENTINEL' "$tmp/public.json" "$tmp/public.html"; then
    echo "Restricted record leaked"; exit 1
fi
python3 - "$tmp/public.json" <<'PY'
import json,sys
with open(sys.argv[1]) as f: s=json.load(f)["snapshot"]
assert {x["kind"] for x in s["current"]} == {"identity","patrimony","initiative","decision","contribution"}
assert s["proposedPatrimonyClp"] == 10000
assert s["receivedPatrimonyClp"] == 0 and s["publicCashBalanceClp"] == 0
initiative=next(x for x in s["current"] if x["kind"]=="initiative")
decision=next(x for x in s["current"] if x["kind"]=="decision")
contribution=next(x for x in s["current"] if x["kind"]=="contribution")
assert decision["relatedInitiativeId"] == initiative["id"] == contribution["relatedInitiativeId"]
assert decision["status"] == "Proposed"
assert "Technical authorship" in contribution["detail"] and "Institutional facilitation" in contribution["detail"]
PY
echo "PASS: complete initial scenario via authenticated Blazor forms and public projection."
# Restart in demo mode over the same data root. The two journals and cookies must be distinct.
kill "$pid"; wait "$pid" || true; pid=""
dotnet src/AliveErp.Web/bin/Release/net10.0/AliveErp.Web.dll --urls "$base" --contentRoot "$PWD/src/AliveErp.Web" --demo=true > "$tmp/demo.log" 2>&1 &
pid=$!
ready=0
for _ in $(seq 1 45); do
    if curl -fsS "$base/" > "$tmp/demo.html" 2>/dev/null; then ready=1; break; fi
    if ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 1
done
if [[ "$ready" != 1 ]]; then cat "$tmp/demo.log"; exit 1; fi
grep -Fq 'MODO DEMOSTRACI' "$tmp/demo.html"
curl -fsS "$base/api/public/ledger" > "$tmp/demo.json"
check "$(status -b "$tmp/cookies" "$base/workspace")" 302
test -f "$tmp/data/institution/journal.json"
test -f "$tmp/data/demo/journal.json"
python3 - "$tmp/demo.json" <<'PY'
import json,sys
with open(sys.argv[1]) as f: doc=json.load(f)
assert doc["demo"] is True
s=doc["snapshot"]
assert s["proposedPatrimonyClp"] == 10000 and s["receivedPatrimonyClp"] == 0
assert s["publicCashBalanceClp"] == 0 and len(s["current"]) == 5
assert all("SINTÉTICA" in x["evidence"] for x in s["current"])
assert not any("Synthetic corrected institution" in x["title"] for x in s["current"])
PY
echo "PASS: explicitly labelled demo with isolated journal and operator session."
