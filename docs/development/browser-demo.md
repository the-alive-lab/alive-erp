# Browser demonstration

This demonstration uses the actual .NET 10 / VSlices / Blazor server and Chromium via Playwright. It is not a recreation of the interface. The runner starts the real app in demo mode with an isolated temporary journal and a synthetic local operator password, then records the public portal, authenticated workspace, correction and receipt of the proposed 10,000 CLP, historical revision, restricted record, public JSON and mobile viewport. No actual institutional data or deployment is involved.

The Verify Alive ERP workflow publishes numbered screenshots, a WebM walkthrough and the final public JSON under the alive-erp-browser-demo artifact (7-day retention). All outputs are generated from the tested commit.

Local reproduction after Release build:

    python -m pip install playwright==1.56.0
    python -m playwright install chromium
    python scripts/browser-demo.py --output artifacts/browser-demo

For Linux, install the Chromium OS dependencies when necessary using playwright install --with-deps chromium. This script deliberately uses an ephemeral journal, a fixed loopback port 5190 and synthetic credentials. Stop any service using that port first. The assertions check actual browser interactions and basic overflow/style loading, not exhaustive visual quality or accessibility.
