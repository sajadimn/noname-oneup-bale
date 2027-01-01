import { readFileSync } from "node:fs";

const ENVIRONMENT = "env:";

export function readConfig(file, environment = process.env) {
  const missing = [];
  const config = JSON.parse(readFileSync(file, "utf8"), (key, value) => {
    if (typeof value !== "string" || !value.startsWith(ENVIRONMENT)) {
      return value;
    }
    const name = value.slice(ENVIRONMENT.length);
    if (!environment[name]) {
      missing.push(`The token ${name} is not set`);
      return "";
    }
    return environment[name];
  });
  return { config, problems: [...missing, ...findProblems(config)] };
}

function isWebAddress(text) {
  try {
    return new URL(text).protocol === "https:";
  } catch {
    return false;
  }
}

export function findProblems(config) {
  const problems = [];
  const origins = config.origins ?? [];
  if (origins.length === 0) {
    problems.push("origins is empty: add the web address of each game");
  }
  for (const origin of origins) {
    if (!isWebAddress(origin) || new URL(origin).origin !== origin) {
      problems.push(`origins: "${origin}" must look like https://games.example.com, with nothing after the name`);
    }
  }
  const games = Object.entries(config.games ?? {});
  if (games.length === 0) {
    problems.push("games is empty");
  }
  for (const [id, game] of games) {
    const products = Object.entries(game.products ?? {});
    if (typeof game.botToken !== "string") {
      problems.push(`${id}: botToken is missing`);
    }
    if (products.length > 0 && typeof game.providerToken !== "string") {
      problems.push(`${id}: providerToken is missing`);
    }
    for (const [sku, product] of products) {
      if (!product.title) {
        problems.push(`${id}: ${sku} has no title`);
      }
      if (!Number.isSafeInteger(product.price) || product.price <= 0) {
        problems.push(`${id}: ${sku} has no price, write it in rials`);
      }
    }
    if (game.start && (!game.start.text || !game.start.button || !isWebAddress(game.start.url))) {
      problems.push(`${id}: start needs a text, a button and the game's https address as url`);
    }
    const weekly = game.weekly;
    if (weekly && !weekly.board) {
      problems.push(`${id}: weekly needs a board`);
    }
    if (weekly?.chat && (!weekly.text?.includes("{winners}") || !weekly.line || !weekly.noName)) {
      problems.push(`${id}: weekly needs a text with {winners}, a line and a noName`);
    }
    if (game.link && !isWebAddress(game.link)) {
      problems.push(`${id}: link must be an https address`);
    }
  }
  return problems;
}
