const MAX_LENGTH = 24;

export function cleanName(name) {
  const plain = String(name ?? "")
    .replace(/[\p{Cc}\u2028\u2029\u202A-\u202E\u2066-\u2069]/gu, " ")
    .replace(/[*_`~[\]()<>{}@#|\\/]/g, "")
    .replace(/(https?:|www\.|\.(ir|com|org|net|me)\b)/gi, "")
    .replace(/\s+/g, " ")
    .trim();
  return [...plain].slice(0, MAX_LENGTH).join("").trim();
}
