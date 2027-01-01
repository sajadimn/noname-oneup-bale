let sent = false;
globalThis.fetch = async (url, options) => {
  const method = url.split("/").at(-1);
  const body = JSON.parse(options.body);
  console.log("BALE", method, JSON.stringify(body));
  await new Promise(r => setTimeout(r, 50));
  if (method === "getUpdates") {
    const result = sent || !globalThis.order ? [] : [
      { update_id: 5, pre_checkout_query: { id: "pc", from: { id: 7 }, total_amount: 500, invoice_payload: globalThis.order } },
      { update_id: 6, message: { successful_payment: { total_amount: 500, invoice_payload: globalThis.order, telegram_payment_charge_id: "pc" } } }];
    if (result.length) sent = true;
    return { status: 200, json: async () => ({ ok: true, result }) };
  }
  if (method === "createInvoiceLink") globalThis.order = body.payload;
  return { status: 200, json: async () => ({ ok: true, result: "inv" }) };
};
