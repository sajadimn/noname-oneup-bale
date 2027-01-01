import { DatabaseSync } from "node:sqlite";

const TABLES = `
  CREATE TABLE IF NOT EXISTS players (game TEXT, id INTEGER, name TEXT, inviter INTEGER, created INTEGER, PRIMARY KEY (game, id));
  CREATE INDEX IF NOT EXISTS players_inviter ON players (game, inviter);
  CREATE TABLE IF NOT EXISTS orders (id TEXT PRIMARY KEY, game TEXT, player INTEGER, sku TEXT, price INTEGER, state TEXT, charge TEXT, created INTEGER);
  CREATE INDEX IF NOT EXISTS orders_player ON orders (game, player, state);
  CREATE TABLE IF NOT EXISTS saves (game TEXT, player INTEGER, revision INTEGER, data TEXT, PRIMARY KEY (game, player));
  CREATE TABLE IF NOT EXISTS scores (game TEXT, board TEXT, player INTEGER, score INTEGER, reached INTEGER, PRIMARY KEY (game, board, player));
  CREATE INDEX IF NOT EXISTS scores_best ON scores (game, board, score DESC);
  CREATE TABLE IF NOT EXISTS weekly (game TEXT, board TEXT, week INTEGER, player INTEGER, score INTEGER, reached INTEGER, PRIMARY KEY (game, board, week, player));
  CREATE INDEX IF NOT EXISTS weekly_best ON weekly (game, board, week, score DESC);
  CREATE TABLE IF NOT EXISTS batches (game TEXT, board TEXT, player INTEGER, batch TEXT, week INTEGER, PRIMARY KEY (game, board, player, batch));
  CREATE TABLE IF NOT EXISTS posts (game TEXT, board TEXT, week INTEGER, PRIMARY KEY (game, board, week));
  CREATE TABLE IF NOT EXISTS errors (game TEXT, version TEXT, message TEXT, stack TEXT, device TEXT, count INTEGER, last INTEGER, PRIMARY KEY (game, version, message));
  CREATE TABLE IF NOT EXISTS offsets (game TEXT PRIMARY KEY, next INTEGER);
`;

export function openStore(file) {
  const db = new DatabaseSync(file);
  db.exec("PRAGMA journal_mode = WAL");
  db.exec(TABLES);
  const get = (sql, ...values) => db.prepare(sql).get(...values);
  const all = (sql, ...values) => db.prepare(sql).all(...values);
  const run = (sql, ...values) => db.prepare(sql).run(...values).changes;

  return {
    seePlayer(game, id, name, inviter, now) {
      const added = run("INSERT OR IGNORE INTO players VALUES (?, ?, ?, ?, ?)", game, id, name, inviter, now);
      if (!added) {
        run("UPDATE players SET name = ? WHERE game = ? AND id = ?", name, game, id);
      }
    },
    countInvited: (game, id) => get("SELECT COUNT(*) AS count FROM players WHERE game = ? AND inviter = ?", game, id).count,

    addOrder: (id, game, player, sku, price, now) =>
      run("INSERT INTO orders VALUES (?, ?, ?, ?, ?, 'new', NULL, ?)", id, game, player, sku, price, now),
    findOrder: (id, game) => get("SELECT * FROM orders WHERE id = ? AND game = ?", id, game),
    payOrder: (id, game, charge) =>
      run("UPDATE orders SET state = 'paid', charge = ? WHERE id = ? AND game = ? AND state = 'new'", charge, id, game),
    consumeOrder: (id, game) => run("UPDATE orders SET state = 'consumed' WHERE id = ? AND game = ? AND state = 'paid'", id, game),
    paidOrders: (game, player) =>
      all("SELECT sku, id AS orderId FROM orders WHERE game = ? AND player = ? AND state = 'paid' ORDER BY created", game, player).map(row => ({ ...row })),

    readSave(game, player) {
      const row = get("SELECT revision, data FROM saves WHERE game = ? AND player = ?", game, player);
      return row ? { ...row } : { revision: 0, data: "" };
    },
    writeSave(game, player, revision, data) {
      if (revision === 0) {
        return run("INSERT OR IGNORE INTO saves VALUES (?, ?, 1, ?)", game, player, data) > 0;
      }
      return run("UPDATE saves SET revision = revision + 1, data = ? WHERE game = ? AND player = ? AND revision = ?", data, game, player, revision) > 0;
    },

    addScore: (game, board, player, score, now) =>
      run(`INSERT INTO scores VALUES (?, ?, ?, ?, ?) ON CONFLICT DO UPDATE SET score = excluded.score, reached = excluded.reached
        WHERE excluded.score > score`, game, board, player, score, now),
    topScores: (game, board, limit) =>
      all(`SELECT s.player, p.name, s.score FROM scores s LEFT JOIN players p ON p.game = s.game AND p.id = s.player
        WHERE s.game = ? AND s.board = ? ORDER BY s.score DESC, s.reached, s.player LIMIT ?`, game, board, limit),
    playerScore(game, board, player) {
      const mine = get("SELECT score, reached FROM scores WHERE game = ? AND board = ? AND player = ?", game, board, player);
      if (!mine) {
        return null;
      }
      const better = get(`SELECT COUNT(*) AS count FROM scores WHERE game = ? AND board = ? AND
        (score > ? OR (score = ? AND (reached < ? OR (reached = ? AND player < ?))))`,
        game, board, mine.score, mine.score, mine.reached, mine.reached, player).count;
      return { rank: better + 1, score: mine.score };
    },

    addWeekly(game, board, week, player, amount, batch, now) {
      db.exec("BEGIN IMMEDIATE");
      try {
        if (run("INSERT OR IGNORE INTO batches VALUES (?, ?, ?, ?, ?)", game, board, player, batch, week) > 0) {
          run(`INSERT INTO weekly VALUES (?, ?, ?, ?, ?, ?) ON CONFLICT DO UPDATE SET score = score + excluded.score, reached = excluded.reached`,
            game, board, week, player, amount, now);
        }
        db.exec("COMMIT");
      } catch (error) {
        db.exec("ROLLBACK");
        throw error;
      }
    },
    topWeekly: (game, board, week, limit) =>
      all(`SELECT w.player, p.name, w.score FROM weekly w LEFT JOIN players p ON p.game = w.game AND p.id = w.player
        WHERE w.game = ? AND w.board = ? AND w.week = ? ORDER BY w.score DESC, w.reached, w.player LIMIT ?`, game, board, week, limit),
    playerWeekly(game, board, week, player) {
      const mine = get("SELECT score, reached FROM weekly WHERE game = ? AND board = ? AND week = ? AND player = ?", game, board, week, player);
      if (!mine) {
        return null;
      }
      const better = get(`SELECT COUNT(*) AS count FROM weekly WHERE game = ? AND board = ? AND week = ? AND
        (score > ? OR (score = ? AND (reached < ? OR (reached = ? AND player < ?))))`,
        game, board, week, mine.score, mine.score, mine.reached, mine.reached, player).count;
      return { rank: better + 1, score: mine.score };
    },
    forgetBatches: week => run("DELETE FROM batches WHERE week < ?", week),
    wasPosted: (game, board, week) => get("SELECT 1 FROM posts WHERE game = ? AND board = ? AND week = ?", game, board, week) !== undefined,
    markPosted: (game, board, week) => run("INSERT OR IGNORE INTO posts VALUES (?, ?, ?)", game, board, week),

    addError(game, { version, message, stack, device }, max, now) {
      const known = run("UPDATE errors SET count = count + 1, last = ?, device = ? WHERE game = ? AND version = ? AND message = ?", now, device, game, version, message);
      if (known === 0 && get("SELECT COUNT(*) AS count FROM errors WHERE game = ?", game).count < max) {
        run("INSERT INTO errors VALUES (?, ?, ?, ?, ?, 1, ?)", game, version, message, stack, device, now);
      }
    },
    listErrors: (game, limit) =>
      all("SELECT version, message, stack, device, count, last FROM errors WHERE game = ? ORDER BY last DESC LIMIT ?", game, limit).map(row => ({ ...row })),
    forgetErrors: before => run("DELETE FROM errors WHERE last < ?", before),

    copyTo: file => run("VACUUM INTO ?", file),

    readOffset: game => get("SELECT next FROM offsets WHERE game = ?", game)?.next ?? 0,
    writeOffset: (game, next) => run("INSERT INTO offsets VALUES (?, ?) ON CONFLICT DO UPDATE SET next = excluded.next", game, next)
  };
}
