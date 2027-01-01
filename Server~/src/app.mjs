import { randomUUID } from "node:crypto";
import { checkInitData } from "./initData.mjs";
import { cleanName } from "./names.mjs";
import { weekEnd, weekStart } from "./week.mjs";

const DAY = 86400;
const MAX_SAVE_LENGTH = 262144;
const MAX_BOARD_LENGTH = 32;
const MAX_TOP = 100;
const DEFAULT_TOP = 20;
const MAX_WEEKLY_AMOUNT = 5000;
const MAX_BATCH_LENGTH = 40;
const MAX_ERRORS = 300;
const MAX_ERROR_TEXT = 500;
const MAX_ERROR_STACK = 2000;
const START = /^\/start(\s|$)/;
const INVITE_PREFIX = "inv_";
const REFUSED = "این سفارش دیگر معتبر نیست. لطفاً دوباره تلاش کنید.";

const own = (object, key) => (typeof key === "string" && Object.hasOwn(object ?? {}, key) ? object[key] : undefined);
const ok = body => ({ status: 200, body });
const fail = (status, error) => ({ status, body: { error } });
const plain = (text, length) => (typeof text === "string" ? text.replace(/[\u0000-\u0008\u000b-\u001f\u007f-\u009f]/g, "").trim().slice(0, length) : "");
const validBoard = board => typeof board === "string" && board.length > 0 && board.length <= MAX_BOARD_LENGTH;

const limitOf = query => Math.min(Math.max(Math.trunc(Number(query.get("limit"))) || DEFAULT_TOP, 1), MAX_TOP);

export function createApp({ config, store, bale, now }) {
  const routes = {
    "POST session": ({ game, user }) => ok({ invited: store.countInvited(game.id, user.id) }),

    "GET products": ({ game }) =>
      ok({ products: Object.entries(game.products ?? {}).map(([sku, product]) => ({ sku, title: product.title, price: product.price })) }),

    "POST invoice": async ({ game, user, body }) => {
      const product = own(game.products, body.sku);
      if (!product) {
        return fail(404, "UNKNOWN_PRODUCT");
      }
      const orderId = randomUUID();
      store.addOrder(orderId, game.id, user.id, body.sku, product.price, now());
      try {
        const invoice = await bale(game.botToken, "createInvoiceLink", {
          title: product.title,
          description: product.description ?? product.title,
          payload: orderId,
          provider_token: game.providerToken,
          prices: [{ label: product.title, amount: product.price }]
        });
        return ok({ orderId, invoice });
      } catch (error) {
        console.error(`${game.id} - createInvoiceLink - ${error.message}`);
        return fail(502, "BALE_NOT_AVAILABLE");
      }
    },

    "GET purchases": ({ game, user }) => ok({ purchases: store.paidOrders(game.id, user.id) }),

    "POST consume": ({ game, user, body }) => {
      const order = typeof body.orderId === "string" ? store.findOrder(body.orderId, game.id) : null;
      if (!order || order.player !== user.id || order.state === "new") {
        return fail(404, "UNKNOWN_PURCHASE");
      }
      store.consumeOrder(order.id, game.id);
      return ok({ sku: order.sku, orderId: order.id });
    },

    "GET save": ({ game, user }) => ok(store.readSave(game.id, user.id)),

    "PUT save": ({ game, user, body }) => {
      if (typeof body.data !== "string" || !Number.isSafeInteger(body.revision) || body.revision < 0) {
        return fail(400, "BAD_SAVE");
      }
      if (body.data.length > MAX_SAVE_LENGTH) {
        return fail(413, "SAVE_TOO_LARGE");
      }
      if (!store.writeSave(game.id, user.id, body.revision, body.data)) {
        return { status: 409, body: store.readSave(game.id, user.id) };
      }
      return ok({ revision: body.revision + 1 });
    },

    "POST score": ({ game, user, body }) => {
      if (!validBoard(body.board) || !Number.isSafeInteger(body.score)) {
        return fail(400, "BAD_SCORE");
      }
      store.addScore(game.id, body.board, user.id, body.score, now());
      return ok(store.playerScore(game.id, body.board, user.id));
    },

    "GET leaderboard": ({ game, user, query }) => {
      const board = query.get("board");
      if (!validBoard(board)) {
        return fail(400, "BAD_BOARD");
      }
      const limit = limitOf(query);
      const top = store.topScores(game.id, board, limit)
        .map((row, index) => ({ rank: index + 1, name: cleanName(row.name), score: row.score, isMe: row.player === user.id }));
      return ok({ top, me: store.playerScore(game.id, board, user.id) });
    },

    "POST weekly": ({ game, user, body }) => {
      if (!game.weekly || body.board !== game.weekly.board || !Number.isSafeInteger(body.amount) || body.amount < 1 || body.amount > MAX_WEEKLY_AMOUNT ||
          typeof body.batch !== "string" || body.batch.length === 0 || body.batch.length > MAX_BATCH_LENGTH) {
        return fail(400, "BAD_SCORE");
      }
      const week = weekStart(now());
      store.addWeekly(game.id, body.board, week, user.id, body.amount, body.batch, now());
      return ok(store.playerWeekly(game.id, body.board, week, user.id));
    },

    "POST error": ({ game, body }) => {
      const message = plain(body.message, MAX_ERROR_TEXT);
      if (!message) {
        return fail(400, "BAD_ERROR");
      }
      store.addError(game.id, { message, stack: plain(body.stack, MAX_ERROR_STACK), version: plain(body.version, MAX_BOARD_LENGTH), device: plain(body.device, MAX_ERROR_TEXT) }, MAX_ERRORS, now());
      return ok({});
    },

    "GET weekly": ({ game, user, query }) => {
      const board = query.get("board");
      if (!game.weekly || board !== game.weekly.board) {
        return fail(400, "BAD_BOARD");
      }
      const week = weekStart(now());
      const top = store.topWeekly(game.id, board, week, limitOf(query))
        .map((row, index) => ({ rank: index + 1, name: cleanName(row.name), score: row.score, isMe: row.player === user.id }));
      return ok({ top, me: store.playerWeekly(game.id, board, week, user.id), secondsLeft: weekEnd(week) - now() });
    }
  };

  function corsHeaders(origin) {
    const allowed = origin && (config.origins ?? []).includes(origin);
    return allowed
      ? {
          "access-control-allow-origin": origin,
          "access-control-allow-methods": "GET, POST, PUT",
          "access-control-allow-headers": "content-type, x-bale-init-data",
          "access-control-max-age": String(DAY),
          vary: "origin"
        }
      : { vary: "origin" };
  }

  function findGame(id) {
    const game = own(config.games, id);
    return game ? { ...game, id } : null;
  }

  function inviterOf(startParam, userId) {
    const id = startParam.startsWith(INVITE_PREFIX) ? Number(startParam.slice(INVITE_PREFIX.length)) : NaN;
    return Number.isSafeInteger(id) && id > 0 && id !== userId ? id : null;
  }

  async function answer({ method, path, initData, body }) {
    const url = new URL(path, "http://server");
    const [, version, gameId, action, rest] = url.pathname.split("/");
    const game = version === "v1" && rest === undefined ? findGame(gameId) : null;
    const route = own(routes, `${method} ${action}`);
    if (!game || !route) {
      return fail(404, "NOT_FOUND");
    }
    const session = checkInitData(initData, game.botToken, now(), config.maxSessionSeconds ?? DAY);
    if (!session) {
      return fail(401, "BAD_PLAYER");
    }
    const { user, startParam } = session;
    store.seePlayer(game.id, user.id, String(user.first_name ?? ""), inviterOf(startParam, user.id), now());
    return route({ game, user, query: url.searchParams, body: body !== null && typeof body === "object" ? body : {} });
  }

  async function welcome(game, chat) {
    const { text, button, url } = game.start;
    await bale(game.botToken, "sendMessage", {
      chat_id: chat.id,
      text,
      reply_markup: { inline_keyboard: [[{ text: button, web_app: { url } }]] }
    });
  }

  async function checkout(game, query) {
    const order = store.findOrder(String(query.invoice_payload), game.id);
    const accepted = order?.state === "new" && order.price === query.total_amount;
    await bale(game.botToken, "answerPreCheckoutQuery", {
      pre_checkout_query_id: query.id,
      ok: accepted,
      ...(accepted ? {} : { error_message: REFUSED })
    });
  }

  function paid(game, payment) {
    const order = store.findOrder(String(payment.invoice_payload), game.id);
    if (!order || order.price !== payment.total_amount) {
      console.error(`${game.id} - Payment without a matching order: ${payment.telegram_payment_charge_id}`);
      return;
    }
    if (!store.payOrder(order.id, game.id, payment.telegram_payment_charge_id ?? "")) {
      console.warn(`${game.id} - Payment already recorded: ${order.id}`);
    }
  }

  return {
    async handle(request) {
      const headers = corsHeaders(request.origin);
      if (request.method === "GET" && request.path === "/health") {
        return { status: 200, headers, body: { ok: true } };
      }
      if (request.method === "OPTIONS") {
        return { status: 204, headers, body: null };
      }
      return { ...(await answer(request)), headers };
    },
    async update(gameId, update) {
      const game = findGame(gameId);
      if (update.pre_checkout_query) {
        await checkout(game, update.pre_checkout_query);
      } else if (update.message?.successful_payment) {
        paid(game, update.message.successful_payment);
      } else if (game.start && update.message?.chat?.type === "private" && START.test(update.message.text ?? "")) {
        await welcome(game, update.message.chat);
      }
    }
  };
}
