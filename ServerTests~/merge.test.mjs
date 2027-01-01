import test from "node:test";
import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { mergeConfigs } from "../Server~/src/merge.mjs";

const one = { port: 9000, database: "mine.db", origins: ["https://a.test"], games: { one: { botToken: "env:ONE" } } };
const two = { database: "bale.db", backups: "backups", origins: ["https://a.test", "https://b.test"], games: { two: { botToken: "env:TWO" } } };

test("another game joins, the server's own settings stay", () => {
  assert.deepEqual(mergeConfigs(one, two), {
    port: 9000, database: "mine.db", backups: "backups", origins: ["https://a.test", "https://b.test"],
    games: { one: { botToken: "env:ONE" }, two: { botToken: "env:TWO" } }
  });
});

test("the same game is replaced whole", () => {
  const next = { games: { one: { botToken: "env:NEW", products: {} } } };
  assert.deepEqual(mergeConfigs(one, next).games, next.games);
});

test("the command prints the merged file, and fails on a broken one", () => {
  const folder = mkdtempSync(join(tmpdir(), "bale merge-"));
  const [a, b, c] = ["a", "b", "c"].map(name => join(folder, name + ".json"));
  writeFileSync(a, JSON.stringify(one));
  writeFileSync(b, JSON.stringify(two));
  writeFileSync(c, "{");
  const command = fileURLToPath(new URL("../Server~/src/merge.mjs", import.meta.url));
  assert.deepEqual(Object.keys(JSON.parse(execFileSync("node", [command, a, b], { encoding: "utf8" })).games), ["one", "two"]);
  assert.throws(() => execFileSync("node", [command, a, c], { stdio: "pipe" }));
});
