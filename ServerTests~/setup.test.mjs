import test from "node:test";
import assert from "node:assert/strict";
import { mkdtempSync, readdirSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";

const root = new URL("../Server~", import.meta.url).href;
const { createApp } = await import(`${root}/src/app.mjs`);
const { openStore } = await import(`${root}/src/store.mjs`);
const { backupDaily } = await import(`${root}/src/backup.mjs`);
const { findProblems, readConfig } = await import(`${root}/src/config.mjs`);

const start = { text: "Hi", button: "Play", url: "https://g.test/demo/" };
const good = () => ({ origins: ["https://g.test"], games: { demo: { botToken: "1:x", providerToken: "W", start, products: { c: { title: "C", price: 500 } } } } });

test("/start gets one reply with the game button, only in a private chat", async () => {
  const calls = [];
  const app = createApp({ config: good(), store: openStore(":memory:"), bale: async (token, method, body) => calls.push({ method, body }), now: () => 1 });
  const say = (text, type = "private") => app.update("demo", { update_id: 1, message: { chat: { id: 5, type }, text } });
  await say("/start");
  await say("/start inv_7");
  assert.equal(calls.length, 2);
  assert.equal(calls[0].method, "sendMessage");
  assert.equal(calls[0].body.chat_id, 5);
  assert.deepEqual(calls[0].body.reply_markup.inline_keyboard, [[{ text: "Play", web_app: { url: start.url } }]]);
  await say("/started");
  await say("hello");
  await say(undefined);
  await say("/start", "group");
  assert.equal(calls.length, 2);
});

test("a game without a start text stays silent", async () => {
  const config = good();
  delete config.games.demo.start;
  const app = createApp({ config, store: openStore(":memory:"), bale: async () => assert.fail("sent"), now: () => 1 });
  await app.update("demo", { update_id: 1, message: { chat: { id: 5, type: "private" }, text: "/start" } });
});

test("config: a good one passes, each mistake is named", () => {
  assert.deepEqual(findProblems(good()), []);
  const broken = change => { const config = good(); change(config); return findProblems(config); };
  assert.match(broken(c => { c.games.demo.products.c.price = 0; })[0], /c has no price/);
  assert.match(broken(c => { c.origins = ["https://g.test/demo/"]; })[0], /nothing after/);
  assert.match(broken(c => { c.origins = ["http://g.test"]; })[0], /origins/);
  assert.match(broken(c => { c.games.demo.start = { ...start, url: "" }; })[0], /start needs/);
  assert.match(broken(c => { c.games = {}; })[0], /games is empty/);
});

test("config: a missing token is named, never printed", () => {
  const file = join(mkdtempSync(join(tmpdir(), "bale-")), "c.json");
  const config = good();
  config.games.demo.botToken = "env:BOT";
  config.games.demo.providerToken = "env:WALLET";
  writeFileSync(file, JSON.stringify(config));
  assert.deepEqual(readConfig(file, { BOT: "1:secret" }).problems, ["The token WALLET is not set"]);
  assert.equal(readConfig(file, { BOT: "1:secret", WALLET: "w" }).config.games.demo.botToken, "1:secret");
});

test("backup: one per day, readable, old ones removed", () => {
  const folder = join(mkdtempSync(join(tmpdir(), "bale-")), "backups");
  const store = openStore(join(mkdtempSync(join(tmpdir(), "bale-")), "live.db"));
  store.writeSave("demo", 1, 0, "hello");
  const day = n => new Date(Date.UTC(2027, 0, n, 12));
  assert.equal(backupDaily(store, folder, 2, day(1)), true);
  assert.equal(backupDaily(store, folder, 2, day(1)), false);
  backupDaily(store, folder, 2, day(2));
  backupDaily(store, folder, 2, day(3));
  assert.deepEqual(readdirSync(folder).sort(), ["bale-2027-01-02.db", "bale-2027-01-03.db"]);
  assert.equal(openStore(join(folder, "bale-2027-01-03.db")).readSave("demo", 1).data, "hello");
});
