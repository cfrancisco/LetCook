import { DurableObject } from "cloudflare:workers";
import { Attempts, network, WINDOW_MS } from "./attempts.js";

/**
 * Where the wrong passwords are counted. There is a single object for the whole world, which answers
 * one call at a time, so the count is exact. Nothing goes to its storage: the server doesn't keep IP
 * addresses.
 */
export class PasswordGuard extends DurableObject {
  #attempts = new Attempts();

  judge(address, isRight) {
    // Cloudflare drops an idle object after 10 seconds, and the counts with it. A timer keeps it.
    if (!isRight) setTimeout(() => {}, WINDOW_MS);
    return this.#attempts.judge(address, isRight);
  }
}

/** See Attempts.judge. Cloudflare writes the header itself: whoever calls can't choose it. */
export const judge = (env, request, isRight) =>
  env.PASSWORD_GUARD.get(env.PASSWORD_GUARD.idFromName("senhas"))
    .judge(network(request.headers.get("CF-Connecting-IP") ?? ""), isRight);
