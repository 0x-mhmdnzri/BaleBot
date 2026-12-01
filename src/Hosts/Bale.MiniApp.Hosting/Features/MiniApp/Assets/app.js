"use strict";

const app = window.Bale?.WebApp;
const platform = document.querySelector("#platform");
const actions = document.querySelector("#actions");
const status = document.querySelector("#result");
const pay = document.querySelector("#pay");
const version = /^([0-9]+)(?:\.([0-9]+))?/.exec(app?.version ?? "");
const supported = Boolean(app && version && app.isMiniAppSupported !== false);
const supports = (major, minor) => supported &&
    (Number(version[1]) > major || Number(version[1]) === major && Number(version[2] ?? 0) >= minor);
const report = message => { status.textContent = message; };
let access;

platform.textContent = supported
    ? "Bale SDK " + app.version + (app.isIframe ? " · Web" : " · Native") +
        (app.isClosingConfirmationEnabled ? " · Close confirmation enabled" : "")
    : "Open in a supported Bale client to use native controls.";

if (supported) {
    document.documentElement.style.colorScheme = app.colorScheme === "dark" ? "dark" : "light";
    for (const [field, css] of Object.entries({
        bg_color: "--app-bg", text_color: "--app-text", button_color: "--app-button",
        button_text_color: "--app-button-text"
    })) {
        const color = app.themeParams?.[field];
        if (/^#[0-9a-f]{6}$/i.test(color ?? "")) document.documentElement.style.setProperty(css, color);
    }
}

function button(label, owner, method, minor, args = [], after = null) {
    const element = document.createElement("button");
    element.textContent = label;
    element.disabled = !supports(1, minor) || typeof owner?.[method] !== "function";
    element.addEventListener("click", () => {
        try {
            owner[method](...args);
            after?.();
        } catch {
            report("The Bale client could not run this action.");
        }
    });
    actions.append(element);
}

const back = () => report("Back button pressed.");
const settings = () => report("Settings button pressed.");
button("Open Bale docs", app, "openLink", 0, ["https://docs.bale.ai/", { try_instant_view: true }]);
button("Add home shortcut", app, "addToHomeScreen", 0);
button("Check home shortcut", app, "checkHomeScreenStatus", 0, [result => report("Home screen status: " + result)]);
button("Request contact", app, "requestContact", 0,
    [sent => report(sent ? "Contact shared. The bot checks sender binding." : "Contact request cancelled.")]);
button("Enable close confirmation", app, "enableClosingConfirmation", 0);
button("Disable close confirmation", app, "disableClosingConfirmation", 0);
button("Expand", app, "expand", 0);
button("Close", app, "close", 0);
button("Match header to theme", app, "setHeaderColor", 1, ["bg_color"]);
button("Scan QR code", app, "showScanQrPopup", 2, [{}]);
button("Send demo data and close", app, "sendData", 2, ["bale-workbench-demo"]);
button("Ask for a review", app, "askReview", 4, [{ delay_seconds: 0 }]);
button("Read clipboard", app, "readTextFromClipboard", 5,
    [value => report(value === null ? "Clipboard unavailable." : "Clipboard text received.")]);
button("Show alert", app, "showAlert", 5, ["Hello from the Bale Mini App"]);
button("Show popup", app, "showPopup", 5, [{ title: "Bale", message: "Popup demo", buttons: [{ type: "ok" }] }]);
button("Show confirm", app, "showConfirm", 5, ["Confirm this action?", ok => report(ok ? "Confirmed." : "Cancelled.")]);

for (const [name, owner, handler] of [["back", app?.BackButton, back], ["settings", app?.SettingsButton, settings]]) {
    const visibility = () => report("Visible: " + Boolean(owner?.isVisible));
    button("Show " + name, owner, "show", 0, [], visibility);
    button("Hide " + name, owner, "hide", 0, [], visibility);
    button("Register " + name + " handler", owner, "onClick", 0, [handler]);
    button("Remove " + name + " handler", owner, "offClick", 0, [handler]);
}
button("Impact haptic", app?.HapticFeedback, "impactOccurred", 5, ["light"], () => report("Impact requested."));
button("Notification haptic", app?.HapticFeedback, "notificationOccurred", 5, ["success"], () => report("Feedback requested."));
button("Selection haptic", app?.HapticFeedback, "selectionChanged", 5, [], () => report("Selection feedback requested."));

for (const [event, minor] of [
    ["backButtonPressed", 0], ["settingsButtonPressed", 0], ["contactRequested", 0], ["homeScreenChecked", 1],
    ["homeScreenAdded", 2], ["homeScreenFailed", 2], ["qrTextReceived", 2], ["scanQrPopupClosed", 2], ["invoiceClosed", 3]
]) {
    const handler = info => {
        if (event === "invoiceClosed") report("Invoice closed. Check settlement in the bot.");
        else if (event === "qrTextReceived") report("QR data received.");
        else report(event + (info?.status ? " · " + info.status : ""));
    };
    if (supports(1, minor) && typeof app.onEvent === "function") {
        try {
            app.onEvent(event, handler);
            window.addEventListener("pagehide", () => app.offEvent?.(event, handler), { once: true });
        } catch { report("The client declined an event subscription."); }
    }
}

async function post(path, body) {
    const headers = { "Content-Type": "application/json" };
    if (access) headers["X-Bale-Session"] = access;
    const response = await fetch(path, { method: "POST", headers, body: JSON.stringify(body), cache: "no-store" });
    if (!response.ok) throw new Error("Request rejected");
    return response.json();
}

if (supported) {
    try { app.ready?.(); } catch { report("The client did not acknowledge readiness."); }
    if (app.initData && supports(1, 3) && typeof app.openInvoice === "function") {
        post("/api/session", { initData: app.initData }).then(session => {
            access = session.access;
            pay.disabled = false;
        }).catch(() => report("Wallet session unavailable. Reopen this Mini App in Bale to authenticate."));
    }
}

pay.addEventListener("click", async () => {
    const orderId = document.querySelector("#order").value.trim();
    if (!access || !orderId) {
        report("Enter an order ID.");
        return;
    }
    pay.disabled = true;
    try {
        const order = await post("/api/invoice", { orderId });
        app.openInvoice(order.invoice, () => report("Wallet closed. Check settlement in the bot."));
    } catch { report("No payable invoice is available for this order."); }
    finally { pay.disabled = false; }
});
