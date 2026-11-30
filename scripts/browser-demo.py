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
