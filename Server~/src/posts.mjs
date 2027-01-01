import { cleanName } from "./names.mjs";
import { previousWeek, weekStart } from "./week.mjs";

const HOUR = 3600;
const DEFAULT_HOUR = 10;
const DEFAULT_WINNERS = 3;

const fill = (text, values) => text.replace(/\{(\w+)\}/g, (found, name) => values[name] ?? found);

export function playButton(game) {
  return game.link ? { reply_markup: { inline_keyboard: [[{ text: game.start?.button ?? "Play", url: game.link }]] } } : {};
}

export async function postWinners(id, game, store, bale, now) {
  const weekly = game.weekly;
  const start = weekStart(now);
  if (!weekly?.chat || now < start + (weekly.hour ?? DEFAULT_HOUR) * HOUR) {
    return false;
  }
  const week = previousWeek(start);
  if (store.wasPosted(id, weekly.board, week)) {
    return false;
  }
  const winners = store.topWeekly(id, weekly.board, week, weekly.winners ?? DEFAULT_WINNERS);
  if (winners.length === 0) {
    return false;
  }
  const lines = winners.map((row, index) => fill(weekly.line, {
    place: index + 1,
    name: cleanName(row.name) || weekly.noName,
    score: row.score
  }));
  await bale(game.botToken, "sendMessage", { chat_id: weekly.chat, text: fill(weekly.text, { winners: lines.join("\n") }), ...playButton(game) });
  store.markPosted(id, weekly.board, week);
  return true;
}
