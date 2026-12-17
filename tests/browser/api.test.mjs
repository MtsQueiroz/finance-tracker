import assert from "node:assert/strict";
import test from "node:test";
import { request, SessionChangedError, setSession } from "../../src/FinanceTracker.Api/wwwroot/api.js";

function pendingResponse() {
  let resolve;
  const response = new Promise(complete => { resolve = complete; });
  return { response, resolve };
}

test("a successful response from the previous account is discarded", async context => {
  const delayed = pendingResponse();
  const fetch = context.mock.method(globalThis, "fetch", () => delayed.response);
  setSession("first-session");
  const update = request("/api/users/me");
  const sent = fetch.mock.calls[0].arguments[1];
  assert.equal(sent.headers.Authorization, "Bearer first-session");

  setSession("second-session");
  assert.equal(sent.signal.aborted, true);
  delayed.resolve(Response.json({ displayName: "Previous account" }));

  await assert.rejects(update, SessionChangedError);
});

test("a response being parsed cannot update a new session", async context => {
  const body = pendingResponse();
  const parsing = pendingResponse();
  context.mock.method(globalThis, "fetch", async () => ({
    ok: true,
    status: 200,
    headers: new Headers({ "content-type": "application/json" }),
    json() {
      parsing.resolve();
      return body.response;
    }
  }));
  setSession("first-session");
  const update = request("/api/users/me");
  await parsing.response;
  setSession("second-session");
  body.resolve({ displayName: "Previous account" });

  await assert.rejects(update, SessionChangedError);
});

test("a delayed 401 cannot end the current account session", async context => {
  const delayed = pendingResponse();
  context.mock.method(globalThis, "fetch", () => delayed.response);
  let logouts = 0;
  const unauthorized = () => { logouts++; };
  setSession("first-session", unauthorized);
  const requestFromPreviousSession = request("/api/users/me");
  setSession("second-session", unauthorized);
  delayed.resolve(new Response(null, { status: 401 }));

  await assert.rejects(requestFromPreviousSession, SessionChangedError);
  assert.equal(logouts, 0);
});

test("a 401 for the current session clears it and notifies the application", async context => {
  const fetch = context.mock.method(globalThis, "fetch", async () => new Response(null, { status: 401 }));
  let logouts = 0;
  setSession("expired-session", () => { logouts++; });

  await assert.rejects(request("/api/users/me"), SessionChangedError);
  await assert.rejects(request("/api/users/me"), SessionChangedError);
  assert.equal(logouts, 1);
  assert.equal(fetch.mock.callCount(), 1);
});

test("an anonymous request does not send the current bearer token", async context => {
  const fetch = context.mock.method(globalThis, "fetch", async () => Response.json({ enabled: false }));
  setSession("current-session");

  assert.deepEqual(await request("/api/demo", { anonymous: true }), { enabled: false });
  assert.equal(fetch.mock.calls[0].arguments[1].headers.Authorization, undefined);
  setSession(null);
});
