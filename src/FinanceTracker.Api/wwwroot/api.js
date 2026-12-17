import { translate } from "./i18n.js";

let session = null;

export class SessionChangedError extends Error {
  constructor() {
    super("A sessão mudou enquanto a solicitação estava em andamento.");
    this.name = "SessionChangedError";
  }
}

class ApiRequestError extends Error {
  constructor(messageKey) {
    super(translate(messageKey));
    this.messageKey = messageKey;
  }
}

export function setSession(token, unauthorized = () => {}) {
  session?.abort.abort();
  session = token ? { token, unauthorized, abort: new AbortController() } : null;
}

function checkSession(requestSession, anonymous) {
  if (!anonymous && (!requestSession || requestSession !== session)) {
    throw new SessionChangedError();
  }
}

export async function request(path, { method = "GET", body, query, anonymous = false } = {}) {
  const requestSession = anonymous ? null : session;
  checkSession(requestSession, anonymous);

  const parameters = new URLSearchParams();
  for (const [name, value] of Object.entries(query ?? {})) {
    if (value !== "") parameters.set(name, value);
  }

  const headers = { Accept: "application/json, application/problem+json" };
  if (requestSession) headers.Authorization = "Bearer " + requestSession.token;
  if (body !== undefined) headers["Content-Type"] = "application/json";

  let response;
  try {
    response = await fetch(path + (parameters.size ? "?" + parameters : ""), {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      credentials: "omit",
      signal: requestSession?.abort.signal
    });
  } catch {
    checkSession(requestSession, anonymous);
    throw new ApiRequestError("connectionError");
  }
  checkSession(requestSession, anonymous);

  if (response.status === 401 && requestSession) {
    setSession(null);
    requestSession.unauthorized();
    throw new SessionChangedError();
  }

  if (response.status === 204) return null;
  let content = null;
  if (response.headers.get("content-type")?.includes("json")) {
    try {
      content = await response.json();
    } catch {
      checkSession(requestSession, anonymous);
      throw new ApiRequestError("invalidResponse");
    }
  }
  checkSession(requestSession, anonymous);

  if (response.ok) {
    if (content === null) throw new ApiRequestError("missingResponse");
    return content;
  }
  throw new ApiRequestError(problemKey(response.status, content));
}

const knownProblems = new Map([
  ["The resource changed. Reload it and try again.", "resourceChanged"],
  ["An account already uses this email.", "emailInUse"],
  ["A category with this name and type already exists.", "duplicateCategory"],
  ["A budget already exists for this category and month.", "duplicateBudget"],
  ["The category is in use or was changed. Reload the data and try again.", "categoryInUse"],
  ["The account changed. Sign in again and retry the request.", "accountChanged"],
  ["Enter a positive amount up to 999999999.99 with at most two decimal places.", "invalidAmount"],
  ["Enter a date between 1900-01-01 and 2100-12-31.", "invalidDate"],
  ["Enter the first day of a month between 1900 and 2100.", "invalidMonth"],
  ["The end date must be on or after the start date.", "reversedDates"],
  ["The current password is incorrect.", "wrongPassword"],
  ["Choose a category of type Income.", "chooseIncomeCategory"],
  ["Choose a category of type Expense.", "chooseExpenseCategory"],
]);

const statusMessages = {
  400: "invalidFields",
  401: "invalidCredentials",
  403: "forbidden",
  404: "notFound",
  409: "conflict",
  429: "tooManyRequests"
};

function problemKey(status, problem) {
  if (status >= 500) return "serverError";
  if (status === 400 || status === 409) {
    const messages = Object.values(problem?.errors ?? {}).flat();
    for (const message of [...messages, problem?.detail]) {
      if (knownProblems.has(message)) return knownProblems.get(message);
    }
  }
  return statusMessages[status] ?? "requestFailed";
}
