import { createHmac, timingSafeEqual } from "node:crypto";

export function checkInitData(initData, botToken, now, maxAgeSeconds) {
  if (!initData || !botToken) {
    return null;
  }
  const fields = new URLSearchParams(initData);
  const hash = Buffer.from(fields.get("hash") ?? "", "hex");
  fields.delete("hash");
  const text = [...fields.keys()].sort().map(key => `${key}=${fields.get(key)}`).join("\n");
  const key = createHmac("sha256", "WebAppData").update(botToken).digest();
  const expected = createHmac("sha256", key).update(text).digest();
  if (hash.length !== expected.length || !timingSafeEqual(hash, expected)) {
    return null;
  }
  const age = now - Number(fields.get("auth_date"));
  if (!(age <= maxAgeSeconds)) {
    return null;
  }
  try {
    const user = JSON.parse(fields.get("user") ?? "");
    return Number.isSafeInteger(user?.id) ? { user, startParam: fields.get("start_param") ?? "" } : null;
  } catch {
    return null;
  }
}
