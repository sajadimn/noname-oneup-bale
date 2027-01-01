import { readFileSync } from "node:fs";
import { createServer } from "node:http";
import { setTimeout as wait } from "node:timers/promises";
import { createApp } from "./app.mjs";
import { callBale } from "./bale.mjs";
import { openStore } from "./store.mjs";

const MAX_BODY_BYTES = 1048576;
const POLL_SECONDS = 25;
const RETRY_MS = 3000;

function readConfig(file) {
  const fromEnvironment = (key, value) => {
    if (typeof value !== "string" || !value.startsWith("env:")) {
      return value;
    }
    const name = value.slice("env:".length);
    if (!process.env[name]) {
      throw new Error(`Environment variable ${name} is missing`);
    }
    return process.env[name];
  };
  return JSON.parse(readFileSync(file, "utf8"), fromEnvironment);
}

async function readBody(request) {
  const chunks = [];
  let size = 0;
  for await (const chunk of request) {
    size += chunk.length;
    if (size > MAX_BODY_BYTES) {
      return { tooLarge: true };
    }
    chunks.push(chunk);
  }
  try {
    return { body: size > 0 ? JSON.parse(Buffer.concat(chunks).toString("utf8")) : null };
  } catch {
    return { invalid: true };
  }
}

function send(response, { status, headers = {}, body }) {
  response.writeHead(status, body ? { ...headers, "content-type": "application/json; charset=utf-8" } : headers);
  response.end(body ? JSON.stringify(body) : undefined);
}

async function poll(gameId, token, store, app) {
  for (;;) {
    try {
      const updates = await callBale(token, "getUpdates", { offset: store.readOffset(gameId), timeout: POLL_SECONDS }, (POLL_SECONDS + 10) * 1000);
      for (const update of updates) {
        await app.update(gameId, update).catch(error => console.error(`${gameId} - Update ${update.update_id} - ${error.message}`));
        store.writeOffset(gameId, update.update_id + 1);
      }
      if (updates.length === 0) {
        await wait(200);
      }
    } catch (error) {
      console.error(`${gameId} - getUpdates - ${error.message}`);
      await wait(RETRY_MS);
    }
  }
}

const config = readConfig(process.argv[2] ?? "config.json");
const store = openStore(config.database ?? "bale.db");
const app = createApp({ config, store, bale: callBale, now: () => Math.floor(Date.now() / 1000) });

createServer(async (request, response) => {
  try {
    const { body, tooLarge, invalid } = await readBody(request);
    if (tooLarge || invalid) {
      send(response, { status: tooLarge ? 413 : 400, body: { error: tooLarge ? "TOO_LARGE" : "BAD_JSON" } });
      return;
    }
    send(response, await app.handle({
      method: request.method,
      path: request.url,
      origin: request.headers.origin,
      initData: request.headers["x-bale-init-data"],
      body
    }));
  } catch (error) {
    console.error(error);
    send(response, { status: 500, body: { error: "SERVER_ERROR" } });
  }
}).listen(config.port ?? 8080, () => console.log(`Listening on ${config.port ?? 8080}`));

for (const [gameId, game] of Object.entries(config.games)) {
  poll(gameId, game.botToken, store, app);
}
