import test from "node:test";
import assert from "node:assert/strict";
import { createHmac } from "node:crypto";

const root = new URL("../Server~", import.meta.url).href;
const { createApp } = await import(`${root}/src/app.mjs`);
const { openStore } = await import(`${root}/src/store.mjs`);

const TOKEN = "1:x";
const NOW = 1800000000;

function initData() {
  const fields = { auth_date: String(NOW), user: JSON.stringify({ id: 7, first_name: "A" }) };
  const text = Object.keys(fields).sort().map(key => `${key}=${fields[key]}`).join("\n");
  const key = createHmac("sha256", "WebAppData").update(TOKEN).digest();
  return new URLSearchParams({ ...fields, hash: createHmac("sha256", key).update(text).digest("hex") }).toString();
}

function open() {
  const store = openStore(":memory:");
  const app = createApp({ config: { origins: [], games: { demo: { botToken: TOKEN } } }, store, bale: async () => {}, now: () => NOW });
  const report = (body, data = initData()) => app.handle({ method: "POST", path: "/v1/demo/error", initData: data, body });
  return { store, report };
}

test("the same error is counted, a new version is its own line", async () => {
  const { store, report } = open();
  const error = { message: "NullReference", stack: "at Shop", version: "1.0", device: "Android" };
  assert.equal((await report(error)).status, 200);
  await report({ ...error, device: "iOS" });
  await report({ ...error, version: "1.1" });
  const list = store.listErrors("demo", 10);
  assert.deepEqual(list.map(row => [row.version, row.count]).sort(), [["1.0", 2], ["1.1", 1]]);
  assert.equal(JSON.stringify(list).includes("\"player\""), false);
});

test("bad, unsigned and endless reports are refused or cut", async () => {
  const { store, report } = open();
  assert.equal((await report({ message: "" })).status, 400);
  assert.equal((await report({ message: 5 })).status, 400);
  assert.equal((await report({ message: "x" }, "user=1")).status, 401);
  await report({ message: "\u001b[2Jm".repeat(1000), stack: "s".repeat(9999) });
  const [error] = store.listErrors("demo", 10);
  assert.equal(error.message.length, 500);
  assert.equal(error.message.includes("\u001b"), false);
  assert.equal(error.stack.length, 2000);
  for (let i = 0; i < 400; i++) {
    await report({ message: `e${i}` });
  }
  assert.equal(store.listErrors("demo", 1000).length, 300);
  store.forgetErrors(NOW + 1);
  assert.equal(store.listErrors("demo", 10).length, 0);
});
