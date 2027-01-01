import { fileURLToPath } from "node:url";
import test from "node:test";
import assert from "node:assert/strict";
import { createHmac } from "node:crypto";
const root = fileURLToPath(new URL("../Server~", import.meta.url));
const { createApp } = await import(`${root}/src/app.mjs`);
const { openStore } = await import(`${root}/src/store.mjs`);
const { postWinners } = await import(`${root}/src/posts.mjs`);
const { cleanName } = await import(`${root}/src/names.mjs`);
const { weekStart } = await import(`${root}/src/week.mjs`);
const { findProblems, readConfig } = await import(`${root}/src/config.mjs`);

const at = text => Math.floor(Date.parse(text) / 1000);
const FRIDAY = at("2027-01-08T20:00:00Z");
const weekly = { board: "stars", chat: "@g", text: "Best:\n{winners}", line: "{place}. {name}: {score}", noName: "Player" };
function sign(id, name, now) {
  const f = { auth_date: String(now - 5), user: JSON.stringify({ id, first_name: name }) };
  const t = Object.keys(f).sort().map(k => `${k}=${f[k]}`).join("\n");
  const key = createHmac("sha256", "WebAppData").update("1:x").digest();
  return new URLSearchParams({ ...f, hash: createHmac("sha256", key).update(t).digest("hex") }).toString();
}
function setup() {
  const clock = { now: FRIDAY }, sent = [], store = openStore(":memory:");
  const game = { botToken: "1:x", link: "https://ble.ir/b/play", start: { button: "Go" }, weekly };
  const app = createApp({ config: { games: { demo: game, plain: { botToken: "1:x" } } }, store, bale: async () => true, now: () => clock.now });
  const call = (method, path, id, body, name = "P" + id) => app.handle({ method, path, initData: sign(id, name, clock.now), body });
  const add = (id, amount, batch, name) => call("POST", "/v1/demo/weekly", id, { board: "stars", amount, batch }, name);
  const post = (fails = false) => postWinners("demo", game, store, async (token, method, body) => { if (fails) throw new Error("down"); sent.push(body); }, clock.now);
  return { clock, sent, store, call, add, post };
}

test("the week turns at Saturday midnight in Tehran", () => {
  assert.equal(weekStart(at("2027-01-08T20:29:59Z")), at("2027-01-01T20:30:00Z"));
  assert.equal(weekStart(at("2027-01-08T20:30:00Z")), at("2027-01-08T20:30:00Z"));
});

test("stars add up, a resent batch counts once, a new week starts empty", async () => {
  const s = setup();
  await s.add(1, 5, "a"); await s.add(1, 5, "a"); await s.add(1, 3, "b"); await s.add(2, 9, "a");
  const answer = (await s.call("GET", "/v1/demo/weekly?board=stars&limit=5", 1)).body;
  assert.deepEqual(answer.top.map(r => [r.rank, r.name, r.score, r.isMe]), [[1, "P2", 9, false], [2, "P1", 8, true]]);
  assert.deepEqual(answer.me, { rank: 2, score: 8 });
  assert.equal(answer.secondsLeft, 1800);
  s.clock.now += 1800;
  assert.deepEqual((await s.call("GET", "/v1/demo/weekly?board=stars", 1)).body, { top: [], me: null, secondsLeft: 604800 });
  await s.add(1, 5, "a");
  assert.equal((await s.call("GET", "/v1/demo/weekly?board=stars", 1)).body.me, null);
});

test("wrong amounts, boards and games are refused", async () => {
  const s = setup();
  for (const amount of [0, -1, 1.5, "5", 5001]) assert.equal((await s.add(1, amount, "a")).status, 400);
  assert.equal((await s.add(1, 1, "")).status, 400);
  assert.equal((await s.call("POST", "/v1/demo/weekly", 1, { board: "other", amount: 1, batch: "a" })).status, 400);
  assert.equal((await s.call("POST", "/v1/plain/weekly", 1, { amount: 1, batch: "a" })).status, 400);
  assert.equal((await s.call("GET", "/v1/plain/weekly?board=stars", 1)).status, 400);
});

test("winners are posted once, on Saturday morning, with the play button", async () => {
  const s = setup();
  await s.add(1, 5, "a"); await s.add(2, 9, "a", "see @spam https://x.ir"); await s.add(3, 2, "a", "@@"); await s.add(4, 1, "a");
  assert.equal(await s.post(), false);
  s.clock.now = at("2027-01-09T06:00:00Z");
  assert.equal(await s.post(), false);
  s.clock.now = at("2027-01-09T06:30:00Z");
  await assert.rejects(s.post(true));
  assert.equal(await s.post(), true);
  assert.equal(await s.post(), false);
  assert.equal(s.sent.length, 1);
  assert.equal(s.sent[0].chat_id, "@g");
  assert.equal(s.sent[0].text, "Best:\n1. see spam x: 9\n2. P1: 5\n3. Player: 2");
  assert.deepEqual(s.sent[0].reply_markup.inline_keyboard, [[{ text: "Go", url: "https://ble.ir/b/play" }]]);
  s.clock.now += 604800;
  assert.equal(await s.post(), false);
});

test("names: no links, markup, tags or line breaks", () => {
  assert.equal(cleanName("<size=99>*علی*\nرضا"), "size=99علی رضا");
  assert.equal(cleanName(null), "");
  assert.equal([...cleanName("😀".repeat(50))].length, 24);
});

test("config: weekly and link mistakes are named, the example is fine but for its tokens", () => {
  const game = extra => findProblems({ origins: ["https://g.test"], games: { d: { botToken: "1:x", ...extra } } });
  assert.deepEqual(game({ weekly, link: "https://ble.ir/b" }), []);
  assert.equal(game({ weekly: { ...weekly, text: "no" } }).length, 1);
  assert.equal(game({ link: "ble.ir/b" }).length, 1);
  assert.deepEqual(readConfig(`${root}/config.example.json`, { MY_GAME_BOT_TOKEN: "1:x", MY_GAME_WALLET_TOKEN: "w" }).problems, []);
});
