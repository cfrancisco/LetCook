// How many wrong passwords an internet address may send. Contract: contracts/servidor.md.
export const MAX_WRONG = 10;
export const WINDOW_MS = 10 * 60 * 1000;

/** Counts the wrong passwords of each address, only in memory. */
export class Attempts {
  #wrong = new Map(); // address -> { count, until }

  /**
   * Called after the password was checked, whatever the result. Returns 0, or how many seconds this
   * address still has to wait: then the answer must be the same for a right and a wrong password.
   */
  judge(address, isRight, now = Date.now()) {
    for (const [key, { until }] of this.#wrong) if (until <= now) this.#wrong.delete(key);

    const entry = this.#wrong.get(address) ?? { count: 0, until: now + WINDOW_MS };
    if (entry.count >= MAX_WRONG) return Math.ceil((entry.until - now) / 1000);
    if (!isRight) {
      entry.count++;
      this.#wrong.set(address, entry);
    }
    return 0;
  }
}

/** An IPv6 connection usually owns a whole /64, so only that part of the address counts. */
export function network(ip) {
  if (!ip.includes(":")) return ip;
  const [start, end] = ip.split("::");
  const groups = start ? start.split(":") : [];
  if (end !== undefined) {
    const last = end ? end.split(":") : [];
    while (groups.length + last.length < 8) groups.push("0");
    groups.push(...last);
  }
  return groups.slice(0, 4).join(":");
}
