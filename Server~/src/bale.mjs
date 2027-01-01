const BASE_URL = "https://tapi.bale.ai";
const TIMEOUT_MS = 8000;

export async function callBale(token, method, body, timeoutMs = TIMEOUT_MS) {
  const response = await fetch(`${BASE_URL}/bot${token}/${method}`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify(body),
    signal: AbortSignal.timeout(timeoutMs)
  });
  const answer = await response.json();
  if (!answer.ok) {
    throw new Error(answer.description ?? `HTTP ${response.status}`);
  }
  return answer.result;
}
