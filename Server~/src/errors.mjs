import { readFileSync } from "node:fs";
import { openStore } from "./store.mjs";

const SHOWN = 30;

const [file, wanted] = process.argv.slice(2);
const config = JSON.parse(readFileSync(file, "utf8"));
const games = Object.keys(config.games ?? {}).filter(id => !wanted || id === wanted);
if (games.length === 0) {
  console.log(`There is no game called ${wanted}. Games: ${Object.keys(config.games ?? {}).join(", ")}`);
  process.exit(1);
}
const store = openStore(config.database ?? "bale.db");
for (const game of games) {
  const errors = store.listErrors(game, SHOWN);
  console.log(`\n${game}: ${errors.length === 0 ? "no errors" : ""}`);
  for (const error of errors) {
    console.log(`\n${error.count} times, last ${new Date(error.last * 1000).toISOString().slice(0, 16).replace("T", " ")}, version ${error.version}, ${error.device}`);
    console.log(error.message);
    if (error.stack) {
      console.log(error.stack);
    }
  }
}
