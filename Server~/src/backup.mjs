import { existsSync, mkdirSync, readdirSync, renameSync, rmSync } from "node:fs";
import { join } from "node:path";

const NAME = /^bale-\d{4}-\d{2}-\d{2}\.db$/;

export function backupDaily(store, folder, keep, date = new Date()) {
  const file = join(folder, `bale-${date.toISOString().slice(0, 10)}.db`);
  if (existsSync(file)) {
    return false;
  }
  mkdirSync(folder, { recursive: true });
  const unfinished = `${file}.tmp`;
  rmSync(unfinished, { force: true });
  store.copyTo(unfinished);
  renameSync(unfinished, file);
  for (const old of readdirSync(folder).filter(name => NAME.test(name)).sort().slice(0, -keep)) {
    rmSync(join(folder, old));
  }
  return true;
}
