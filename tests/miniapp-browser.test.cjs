const assert = require("node:assert/strict");
const { readFileSync } = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const { runInNewContext } = require("node:vm");

const source = readFileSync(path.join(__dirname, "../src/Hosts/Bale.MiniApp.Hosting/Features/MiniApp/Assets/app.js"), "utf8");

function run(webApp) {
    const controls = [];
    const events = new Map();
    const nodes = {
        "#platform": {},
        "#result": {},
        "#pay": { disabled: true, addEventListener() {} },
        "#actions": { append(element) { controls.push(element); } }
    };
    const window = {
        Bale: webApp ? { WebApp: webApp } : undefined,
        addEventListener(event, callback) {
            if (!events.has(event)) events.set(event, []);
            events.get(event).push(callback);
        }
    };
    const document = {
        querySelector(selector) { return nodes[selector]; },
        documentElement: { style: { setProperty() {} } },
        createElement() {
            return { addEventListener(_, callback) { this.click = callback; } };
        }
    };
    runInNewContext(source, {
        window, document,
        fetch() { assert.fail("This scenario should not authenticate over HTTP"); }
    });
    return { controls, events, nodes };
}

test("A regular browser shows a fallback and disables SDK actions", () => {
    const { controls, nodes } = run(undefined);
    assert.match(nodes["#platform"].textContent, /supported Bale client/);
    assert.ok(controls.length > 10);
    assert.ok(controls.every(control => control.disabled));
    assert.equal(nodes["#pay"].disabled, true);
});

test("SDK version gates controls and native actions wait for a click", () => {
    const calls = [];
    const subscribed = [];
    const removed = [];
    const { controls, events } = run({
        version: "1.0", isMiniAppSupported: true,
        ready() { calls.push("ready"); },
        openLink() { calls.push("link"); },
        showAlert() { calls.push("alert"); },
        onEvent(name) { subscribed.push(name); },
        offEvent(name) { removed.push(name); }
    });
    assert.deepEqual(calls, ["ready"]);
    assert.equal(controls.find(control => control.textContent === "Show alert").disabled, true);
    const link = controls.find(control => control.textContent === "Open Bale docs");
    assert.equal(link.disabled, false);
    link.click();
    assert.deepEqual(calls, ["ready", "link"]);
    assert.deepEqual(subscribed, ["backButtonPressed", "settingsButtonPressed", "contactRequested"]);
    for (const detach of events.get("pagehide")) detach();
    assert.deepEqual(removed, subscribed);
});
