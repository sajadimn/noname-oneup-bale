import { callBale } from "./bale.mjs";
import { readConfig } from "./config.mjs";
import { playButton } from "./posts.mjs";

const [file, id, ...words] = process.argv.slice(2);
const text = words.join(" ").replaceAll("\\n", "\n").trim();
const { config } = readConfig(file);
const game = Object.hasOwn(config.games ?? {}, id ?? "") ? config.games[id] : null;
if (!game || !text || !game.news?.length) {
  console.error(`Usage: bale-server-post game-id "text". Games: ${Object.keys(config.games ?? {}).join(", ")}. The game needs "news" with its channels and groups.`);
  process.exit(1);
}
for (const chat of game.news) {
  try {
    await callBale(game.botToken, "sendMessage", { chat_id: chat, text, ...playButton(game) });
    console.log(`Posted in ${chat}`);
  } catch (error) {
    console.error(`${chat}: ${error.message}. Is the bot an admin there?`);
    process.exitCode = 1;
  }
}
