import { callBale } from "./bale.mjs";
import { readConfig } from "./config.mjs";

const { config, problems } = readConfig(process.argv[2] ?? "config.json");
for (const [id, game] of Object.entries(config.games ?? {})) {
  if (!game.botToken) {
    continue;
  }
  try {
    const bot = await callBale(game.botToken, "getMe", {});
    console.log(`${id}: connected to @${bot.username}`);
  } catch (error) {
    problems.push(`${id}: Bale did not accept the bot token (${error.message})`);
  }
}
for (const problem of problems) {
  console.log(`- ${problem}`);
}
console.log(problems.length > 0 ? "Not ready yet." : "Everything is ready.");
process.exitCode = problems.length > 0 ? 1 : 0;
