import test from "node:test";
import assert from "node:assert/strict";
import { createHmac } from "node:crypto";

const root = new URL("../Server~", import.meta.url).href;
const { createApp } = await import(`${root}/src/app.mjs`);
const { openStore } = await import(`${root}/src/store.mjs`);
const { checkInitData } = await import(`${root}/src/initData.mjs`);

const TOKEN = "123:secret";
const NOW = 1_800_000_000;

function sign(fields, token = TOKEN) {
  const text = Object.keys(fields).sort().map(key => `${key}=${fields[key]}`).join("\n");
  const key = createHmac("sha256", "WebAppData").update(token).digest();
  const hash = createHmac("sha256", key).update(text).digest("hex");
  return new URLSearchParams({ ...fields, hash }).toString();
}

function player(id, extra = {}) {
  return sign({ auth_date: String(NOW - 10), query_id: "q", user: JSON.stringify({ id, first_name: "P" + id }), ...extra });
}

function setup(options = {}) {
  const calls = [];
  const bale = async (token, method, body) => {
    calls.push({ token, method, body });
    if (options.baleFails) {
      throw new Error("down");
    }
    return method === "createInvoiceLink" ? "invoice-" + calls.length : true;
  };
  const config = {
    origins: ["https://game.test"],
    games: {
      demo: { botToken: TOKEN, providerToken: "WALLET", products: { coins_1: { title: "Coins", description: "Coins", price: 50000 } } },
      other: { botToken: "999:other", providerToken: "", products: {} }
    }
  };
  const app = createApp({ config, store: openStore(":memory:"), bale, now: () => NOW });
  const call = (method, path, initData, body, origin) => app.handle({ method, path, initData, body, origin });
  return { app, call, calls };
}

async function buy(s, id) {
  const made = await s.call("POST", "/v1/demo/invoice", player(id), { sku: "coins_1" });
  const from = { id };
  await s.app.update("demo", { update_id: 1, pre_checkout_query: { id: "pc", from, currency: "IRR", total_amount: 50000, invoice_payload: made.body.orderId } });
  await s.app.update("demo", { update_id: 2, message: { from, successful_payment: { currency: "IRR", total_amount: 50000, invoice_payload: made.body.orderId, telegram_payment_charge_id: "pc", provider_payment_charge_id: "tr" } } });
  return made.body.orderId;
}

test("init data: real accepted, changed, wrong bot, old and empty refused", () => {
  const good = player(7);
  assert.equal(checkInitData(good, TOKEN, NOW, 3600).user.id, 7);
  assert.equal(checkInitData(good.replace("P7", "P8"), TOKEN, NOW, 3600), null);
  assert.equal(checkInitData(good, "1:x", NOW, 3600), null);
  assert.equal(checkInitData(good, TOKEN, NOW + 7200, 3600), null);
  assert.equal(checkInitData("", TOKEN, NOW, 3600), null);
  assert.equal(checkInitData("hash=zz", TOKEN, NOW, 3600), null);
});

test("every call needs a real player and a known game", async () => {
  const s = setup();
  assert.equal((await s.call("GET", "/v1/demo/save", "")).status, 401);
  assert.equal((await s.call("GET", "/v1/other/save", player(1))).status, 401);
  assert.equal((await s.call("GET", "/v1/nope/save", player(1))).status, 404);
  assert.equal((await s.call("GET", "/v1/constructor/save", player(1))).status, 404);
});

test("products list hides nothing but tokens", async () => {
  const s = setup();
  const answer = await s.call("GET", "/v1/demo/products", player(1));
  assert.deepEqual(answer.body, { products: [{ sku: "coins_1", title: "Coins", price: 50000 }] });
});

test("invoice uses the server's price", async () => {
  const s = setup();
  const answer = await s.call("POST", "/v1/demo/invoice", player(1), { sku: "coins_1", price: 1 });
  assert.equal(answer.status, 200);
  assert.equal(answer.body.invoice, "invoice-1");
  assert.deepEqual(s.calls[0].body.prices, [{ label: "Coins", amount: 50000 }]);
  assert.equal(s.calls[0].body.provider_token, "WALLET");
  assert.equal((await s.call("POST", "/v1/demo/invoice", player(1), { sku: "toString" })).status, 404);
  assert.equal((await setup({ baleFails: true }).call("POST", "/v1/demo/invoice", player(1), { sku: "coins_1" })).status, 502);
});

test("paid purchase is listed once and consumed once", async () => {
  const s = setup();
  const orderId = await buy(s, 1);
  assert.equal(s.calls.at(-1).body.ok, true);
  const list = await s.call("GET", "/v1/demo/purchases", player(1));
  assert.deepEqual(list.body, { purchases: [{ sku: "coins_1", orderId }] });
  assert.deepEqual((await s.call("GET", "/v1/demo/purchases", player(2))).body.purchases, []);
  assert.equal((await s.call("POST", "/v1/demo/consume", player(2), { orderId })).status, 404);
  assert.equal((await s.call("POST", "/v1/demo/consume", player(1), { orderId })).body.sku, "coins_1");
  assert.equal((await s.call("POST", "/v1/demo/consume", player(1), { orderId })).status, 200);
  assert.deepEqual((await s.call("GET", "/v1/demo/purchases", player(1))).body.purchases, []);
});

test("unpaid order is never listed or consumed", async () => {
  const s = setup();
  const made = await s.call("POST", "/v1/demo/invoice", player(1), { sku: "coins_1" });
  assert.deepEqual((await s.call("GET", "/v1/demo/purchases", player(1))).body.purchases, []);
  assert.equal((await s.call("POST", "/v1/demo/consume", player(1), { orderId: made.body.orderId })).status, 404);
});

test("checkout refuses a wrong amount, unknown order, other game and second payment", async () => {
  const s = setup();
  const made = await s.call("POST", "/v1/demo/invoice", player(1), { sku: "coins_1" });
  const ask = async (game, change) => {
    await s.app.update(game, { update_id: 1, pre_checkout_query: { id: "a", from: { id: 1 }, currency: "IRR", total_amount: 50000, invoice_payload: made.body.orderId, ...change } });
    return s.calls.at(-1).body.ok;
  };
  assert.equal(await ask("demo", { total_amount: 1 }), false);
  assert.equal(await ask("demo", { invoice_payload: "none" }), false);
  assert.equal(await ask("other", {}), false);
  assert.equal(await ask("demo", {}), true);
  await buy(s, 1);
  const paid = (await s.call("GET", "/v1/demo/purchases", player(1))).body.purchases[0].orderId;
  assert.equal(await ask("demo", { invoice_payload: paid }), false);
});

test("save keeps the newest and reports a conflict", async () => {
  const s = setup();
  assert.deepEqual((await s.call("GET", "/v1/demo/save", player(1))).body, { revision: 0, data: "" });
  assert.equal((await s.call("PUT", "/v1/demo/save", player(1), { revision: 0, data: "a" })).body.revision, 1);
  const conflict = await s.call("PUT", "/v1/demo/save", player(1), { revision: 0, data: "b" });
  assert.equal(conflict.status, 409);
  assert.deepEqual(conflict.body, { revision: 1, data: "a" });
  assert.equal((await s.call("PUT", "/v1/demo/save", player(1), { revision: 1, data: "x".repeat(300000) })).status, 413);
  assert.equal((await s.call("PUT", "/v1/demo/save", player(1), { revision: 1, data: 5 })).status, 400);
  assert.equal((await s.call("GET", "/v1/demo/save", player(2))).body.revision, 0);
});

test("leaderboard keeps the best score and gives the player's rank", async () => {
  const s = setup();
  for (const [id, score] of [[1, 10], [2, 30], [3, 20], [1, 5]]) {
    assert.equal((await s.call("POST", "/v1/demo/score", player(id), { board: "level", score })).status, 200);
  }
  const answer = await s.call("GET", "/v1/demo/leaderboard?board=level&limit=2", player(1));
  assert.deepEqual(answer.body.top.map(row => [row.rank, row.name, row.score]), [[1, "P2", 30], [2, "P3", 20]]);
  assert.deepEqual(answer.body.me, { rank: 3, score: 10 });
  assert.equal((await s.call("POST", "/v1/demo/score", player(1), { board: "level", score: "9" })).status, 400);
  assert.equal((await s.call("GET", "/v1/demo/leaderboard?board=empty", player(1))).body.me, null);
});

test("an invite counts once, for new players only, never for yourself", async () => {
  const s = setup();
  const start = (id, param) => s.call("POST", "/v1/demo/session", player(id, param ? { start_param: param } : {}));
  await start(1);
  await start(2, "inv_1");
  await start(2, "inv_1");
  await start(3, "inv_3");
  await start(4);
  await start(4, "inv_1");
  assert.equal((await start(1)).body.invited, 1);
  assert.equal((await start(3)).body.invited, 0);
});

test("only listed origins are allowed", async () => {
  const s = setup();
  assert.equal((await s.call("OPTIONS", "/v1/demo/save", "", null, "https://game.test")).headers["access-control-allow-origin"], "https://game.test");
  assert.equal((await s.call("OPTIONS", "/v1/demo/save", "", null, "https://bad.test")).headers["access-control-allow-origin"], undefined);
});
