import { readFileSync, realpathSync } from "node:fs";
import { pathToFileURL } from "node:url";

export function mergeConfigs(current, next) {
  return {
    ...next,
    ...current,
    origins: [...new Set([...(current.origins ?? []), ...(next.origins ?? [])])],
    games: { ...current.games, ...next.games }
  };
}

if (process.argv[1] && import.meta.url === pathToFileURL(realpathSync(process.argv[1])).href) {
  const [current, next] = process.argv.slice(2).map(file => JSON.parse(readFileSync(file, "utf8")));
  console.log(JSON.stringify(mergeConfigs(current, next), null, 2));
}
