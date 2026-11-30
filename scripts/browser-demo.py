"""Capture the actual .NET/Blazor application in an isolated synthetic demo."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import time
import urllib.request

from playwright.sync_api import sync_playwright, expect

ROOT = Path(__file__).resolve().parents[1]
PASSWORD = "synthetic-browser-demo-not-a-secret"
BASE = "http://127.0.0.1:5190"
PRIVATE = "DEMO_PRIVATE_NOTE_NOT_FOR_PUBLICATION"
RESTRICTED = "DEMO_RESTRICTED_MOVEMENT"
parser = argparse.ArgumentParser()
parser.add_argument("--output", default="artifacts/browser-demo")
args = parser.parse_args()
output = Path(args.output).resolve()
output.mkdir(parents=True, exist_ok=True)
captures = []

def snap(page, name, full=False):
    page.screenshot(path=output / (name + ".png"), full_page=full, animations="disabled")
    captures.append(name + ".png")
    print("Captured " + name, flush=True)
    page.wait_for_timeout(850)  # intentional dwell for the walkthrough recording

def assert_layout(page):
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1"), "Horizontal overflow"
    assert page.evaluate("getComputedStyle(document.querySelector('.topbar')).backgroundColor") == "rgb(255, 255, 255)"
    assert page.evaluate("getComputedStyle(document.querySelector('h1')).fontSize") != "32px"

def visit_public(page):
    page.get_by_role("link", name="Transparencia", exact=True).click()
    expect(page.get_by_role("heading", name="Transparencia verificable.")).to_be_visible()

def extended_walkthrough(page):
    """The two new issues, using actual forms and the same operational journal."""
    def snapshot():
        return page.request.get(BASE + "/api/public/ledger").json()["snapshot"]

    def fill(fields):
        for name, value in fields.items():
            field = page.locator(f'[name="{name}"]')
            if field.evaluate("(e) => e.tagName") == "SELECT":
                field.select_option(str(value))
            else:
                field.fill(str(value))

    def save(fields, edit=False):
        fill(fields)
        fill({"evidence": "EVIDENCIA SINTÉTICA — caso experimental",
              "reason": "Demostración de capacidad experimental"})
        page.get_by_role("button", name="Guardar nueva revisión" if edit else "Registrar", exact=True).click()
        expect(page.get_by_role("heading", name="Institutional Workspace")).to_be_visible()

    def create(kind, fields, sample=""):
        before = {x["id"] for x in snapshot()["current"]}
        page.goto(BASE + "/workspace/lifecycle/new/" + kind + sample)
        save(fields)
        created = [x for x in snapshot()["current"] if x["id"] not in before and x["kind"] == kind]
        assert len(created) == 1, (kind, created)
        return created[0]["id"]

    def edit(record, fields, sample=""):
        page.goto(BASE + "/workspace/lifecycle/edit/" + record + sample)
        save(fields, edit=True)

    initiative = next(x["id"] for x in snapshot()["current"] if x["kind"] == "initiative")
    author = create("party", {"name": "Persona autora sintética", "type": "Person"})
    lab = create("party", {"name": "Institución sintética", "type": "Institution"})
    alternative = create("party", {"name": "Persona alternativa sintética", "type": "Person"})
    proposal = create("proposal", {"submitterId": author, "title": "Propuesta sintética",
        "purpose": "Explorar un mecanismo", "question": "¿Qué aprendemos?", "stage": "Submitted"})
    edit(proposal, {"stage": "Accepted"})
    create("admission", {"proposalId": proposal, "initiativeId": initiative, "foundation": "Fundamento sintético"})
    original = create("realization", {"initiativeId": initiative, "title": "Realización original sintética",
        "outputReference": "Referencia sintética original"})
    other = create("realization", {"initiativeId": initiative, "title": "Realización alternativa sintética",
        "outputReference": "Referencia sintética alternativa"})
    credit = create("attribution", {"realizationId": original, "partyId": author, "role": "Autoría",
        "merit": "Mérito sintético original"})
    create("allocation", {"initiativeId": initiative, "ownerId": alternative, "facilitatorId": lab,
        "resource": "Cómputo sintético de tercero", "quantity": "10 horas", "stage": "Proposed"})
    claim = create("rights-claim", {"realizationId": original, "holderId": author,
        "right": "Reproducción", "scope": "Código fuente sintético", "basisPoints": 10000})
    other_claim = create("rights-claim", {"realizationId": other, "holderId": alternative,
        "right": "Reproducción", "scope": "Código fuente sintético", "basisPoints": 10000})
    license_id = create("license", {"realizationId": original, "name": "MIT (ejemplo sintético)",
        "scope": "Código fuente sintético", "reference": "Referencia sintética de licencia"})
    transfer = create("rights-transfer", {"claimId": claim, "fromId": author, "toId": lab,
        "basisPoints": 4000, "stage": "Intended", "date": "2025-01-01", "actOrder": 0,
        "conditions": "Sujeto a constitución y formalización"})
    s = snapshot()
    assert s["publicCashBalanceClp"] == 10000
    assert [(x["holderId"], x["basisPoints"]) for x in s["reportedHoldings"] if x["claimId"] == claim] == [(author, 10000)]
    assert [(x["holderId"], x["basisPoints"]) for x in s["reportedHoldings"] if x["claimId"] == other_claim] == [(alternative, 10000)]
    page.get_by_role("heading", name="Titularidad registrada · vista operacional").scroll_into_view_if_needed()
    snap(page, "12-holdings-before-effective-transfer")
    page.goto(BASE + "/workspace/lifecycle/edit/" + transfer)
    expect(page.locator('select[name="stage"]')).to_have_value("Intended")
    snap(page, "13-prefundational-intent", full=True)

    # Explicitly synthetic constitution assertion, not actual Alive Lab legal status.
    identity = next(x["id"] for x in s["current"] if x["kind"] == "identity")
    page.goto(BASE + "/workspace/edit/" + identity)
    save({"status": "Constituted", "legalEvidence": "EVIDENCIA SINTÉTICA — constitución hipotética"}, edit=True)
    edit(transfer, {"stage": "Effective", "actOrder": 1, "instrument": "Instrumento sintético ficticio"})
    s = snapshot()
    assert {(x["holderId"], x["basisPoints"]) for x in s["reportedHoldings"] if x["claimId"] == claim} == {(author,6000),(lab,4000)}
    assert all(any(x["id"] == i for x in s["current"]) for i in [credit,license_id])
    page.get_by_role("heading", name="Titularidad registrada · vista operacional").scroll_into_view_if_needed()
    snap(page, "14-shared-holdings-after-declared-transfer")

    delib = create("deliberation", {}, "?sample=first")
    s = snapshot()
    d = next(x["deliberation"] for x in s["current"] if x["id"] == delib)
    assert d["report"]["result"] == "" and len(d["report"]["rounds"][0]["simulations"]) == 3
    page.goto(BASE + "/workspace/lifecycle/edit/" + delib)
    expect(page.get_by_text("Ronda 1 · sin mayoría suficiente", exact=True)).to_be_visible()
    page.locator(".round-view").first.scroll_into_view_if_needed()
    snap(page, "15-deliberation-no-majority", full=True)
    page.get_by_role("link", name="Cargar reformulación sintética").click()
    save({}, edit=True)
    s = snapshot()
    d = next(x["deliberation"] for x in s["current"] if x["id"] == delib)
    assert d["report"]["result"] == "ab" and len(d["transcript"]["rounds"]) == 2
    assert len([x for x in s["history"] if x["id"] == delib]) == 2
    page.goto(BASE + "/")
    expect(page.get_by_text("Combinar A y B", exact=True).first).to_be_visible()
    page.locator(".round-view").first.scroll_into_view_if_needed()
    snap(page, "16-public-deliberation-result")
    page.get_by_role("heading", name="Titularidad declarada y publicable").scroll_into_view_if_needed()
    snap(page, "17-public-holdings")
    assert_layout(page)
    print("PASS: real browser lifecycle, prefundational intent, shared rights, retained merit/license, two deliberation rounds and public replay", flush=True)
    return page.request.get(BASE + "/api/public/ledger").json()

with tempfile.TemporaryDirectory(prefix="alive-erp-browser-demo-") as temp:
    env = {**os.environ, "ASPNETCORE_ENVIRONMENT": "Development",
           "ALIVE_ERP_DATA_DIR": str(Path(temp) / "data"),
           "ALIVE_ERP_OPERATOR_PASSWORD": PASSWORD}
    with open(Path(temp) / "server.log", "w+", encoding="utf-8") as log:
        server = subprocess.Popen(
            ["dotnet", str(ROOT / "src/AliveErp.Web/bin/Release/net10.0/AliveErp.Web.dll"),
             "--urls", BASE, "--contentRoot", str(ROOT / "src/AliveErp.Web"), "--demo=true"],
            cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT)
        try:
            for _ in range(60):
                try:
                    with urllib.request.urlopen(BASE + "/", timeout=1) as response:
                        if response.status == 200:
                            break
                except OSError:
                    if server.poll() is not None:
                        raise RuntimeError("Demo server exited")
                    time.sleep(0.5)
            else:
                raise RuntimeError("Demo server did not start")

            with sync_playwright() as p:
                browser = p.chromium.launch(headless=True)
                context = browser.new_context(viewport={"width": 1360, "height": 960},
                    device_scale_factor=1, locale="es-CL", color_scheme="light",
                    record_video_dir=str(output / "recordings"),
                    record_video_size={"width": 1360, "height": 960})
                page = context.new_page()
                video = page.video
                errors = []
                page.on("pageerror", lambda error: errors.append(str(error)))
                try:
                    page.goto(BASE + "/")
                    expect(page.get_by_role("heading", name="Transparencia verificable.")).to_be_visible()
                    expect(page.locator(".demo")).to_contain_text("MODO DEMOSTRACIÓN")
                    assert_layout(page)
                    initial = page.request.get(BASE + "/api/public/ledger").json()
                    assert initial["demo"] is True
                    assert initial["snapshot"]["proposedPatrimonyClp"] == 10000
                    assert initial["snapshot"]["receivedPatrimonyClp"] == 0
                    snap(page, "01-public-portal")
                    snap(page, "02-public-portal-full", full=True)
                    page.get_by_role("link", name="Workspace", exact=True).click()
                    expect(page.get_by_role("heading", name="Iniciar sesión")).to_be_visible()
                    snap(page, "03-login")
                    page.locator('input[name="password"]').fill(PASSWORD)
                    page.get_by_role("button", name="Ingresar al workspace").click()
                    expect(page.get_by_role("heading", name="Institutional Workspace")).to_be_visible()
                    assert_layout(page)
                    snap(page, "04-workspace")
                    snap(page, "05-workspace-full", full=True)

                    patrimony = page.locator("article.panel.record").filter(has_text="Aporte fundacional propuesto")
                    patrimony.get_by_role("link", name="Revisar / corregir").click()
                    expect(page.get_by_role("heading", name="Revisión de registro")).to_be_visible()
                    page.locator('select[name="status"]').select_option("Received")
                    page.locator('input[name="title"]').fill("Aporte fundacional recibido (simulado)")
                    page.locator('textarea[name="evidence"]').fill("EVIDENCIA SINTÉTICA — comprobante ficticio de recepción")
                    page.locator('textarea[name="reason"]').fill("Demostración: registrar recepción conservando la propuesta original.")
                    page.locator('textarea[name="privateNote"]').fill(PRIVATE)
                    snap(page, "06-correction-form", full=True)
                    page.get_by_role("button", name="Guardar nueva revisión").click()
                    expect(page.get_by_role("heading", name="Institutional Workspace")).to_be_visible()
                    expect(page.get_by_text(PRIVATE, exact=False).first).to_be_visible()
                    visit_public(page)
                    corrected = page.request.get(BASE + "/api/public/ledger").json()["snapshot"]
                    assert corrected["proposedPatrimonyClp"] == 0
                    assert corrected["receivedPatrimonyClp"] == 10000
                    assert corrected["publicCashBalanceClp"] == 10000
                    assert PRIVATE not in json.dumps(corrected)
                    assert PRIVATE not in page.locator("body").inner_text()
                    snap(page, "07-public-after-receipt")
                    history = page.locator("summary").filter(has_text=re.compile("Aporte fundacional propuesto.*revisión 1"))
                    history.click()
                    snap(page, "08-original-revision", full=True)

                    page.get_by_role("link", name="Workspace", exact=True).click()
                    page.locator('a[href="/workspace/new/movement"]').click()
                    page.locator('input[name="title"]').fill(RESTRICTED)
                    page.locator('select[name="status"]').select_option("Income")
                    page.locator('input[name="amount"]').fill("500")
                    page.locator('textarea[name="evidence"]').fill("EVIDENCIA SINTÉTICA — ingreso privado ficticio")
                    page.locator('textarea[name="reason"]').fill("Demostración de clasificación")
                    page.locator('select[name="disclosure"]').select_option("Restricted")
                    page.locator('textarea[name="restrictionReason"]').fill("Ejemplo de protección de información")
                    page.get_by_role("button", name="Registrar").click()
                    expect(page.get_by_role("heading", name="Institutional Workspace")).to_be_visible()
                    expect(page.get_by_role("heading", name=RESTRICTED)).to_be_visible()
                    page.get_by_role("heading", name=RESTRICTED).scroll_into_view_if_needed()
                    snap(page, "09-restricted-record")
                    visit_public(page)
                    public = page.request.get(BASE + "/api/public/ledger").json()
                    assert RESTRICTED not in json.dumps(public)
                    assert PRIVATE not in json.dumps(public)
                    assert RESTRICTED not in page.locator("body").inner_text()
                    assert public["snapshot"]["publicCashBalanceClp"] == 10000
                    page.get_by_role("link", name="Consultar JSON público").click()
                    expect(page.locator("body")).to_contain_text("publicCashBalanceClp")
                    snap(page, "10-public-json")
                    public = extended_walkthrough(page)
                    assert not errors, errors
                    (output / "public-snapshot.json").write_text(json.dumps(public, ensure_ascii=False, indent=2), encoding="utf-8")
                finally:
                    context.close()
                    if video:
                        video.save_as(str(output / "alive-erp-walkthrough.webm"))
                        video.delete()
                mobile = browser.new_context(viewport={"width": 390, "height": 844},
                    device_scale_factor=1, is_mobile=True, has_touch=True, locale="es-CL")
                mobile_page = mobile.new_page()
                mobile_page.goto(BASE + "/")
                expect(mobile_page.get_by_role("heading", name="Transparencia verificable.")).to_be_visible()
                assert_layout(mobile_page)
                snap(mobile_page, "11-mobile-public")
                mobile.close()
                browser.close()
            print("PASS: real Chromium browser, demo mode, authenticated correction, public history, privacy, desktop and mobile layout", flush=True)
            (output / "README.txt").write_text(
                "Alive ERP — real Blazor application captured with Playwright Chromium.\n"
                "All records and operator credentials are synthetic. No production service is used.\n"
                "Open alive-erp-walkthrough.webm for the recorded interaction or the numbered PNGs.\n"
                "The public-snapshot.json file is the actual public API response after the demonstration.\n"
                + "\n".join(captures) + "\n", encoding="utf-8")
        except BaseException:
            log.seek(0)
            print(log.read()[-8000:], flush=True)
            raise
        finally:
            server.terminate()
            try:
                server.wait(timeout=10)
            except subprocess.TimeoutExpired:
                server.kill()
                server.wait()
