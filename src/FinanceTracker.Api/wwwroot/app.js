import { request, SessionChangedError, setSession } from "./api.js";
import { initializeLanguage, setText } from "./i18n.js";
import {
  clearSummary, element, fillCategories, renderBudgets, renderCategories, renderPagination, renderSummary,
  renderTransactions, showMessage
} from "./render.js";

const navigation = [...document.querySelectorAll("[data-view]")];
const authModes = [...document.querySelectorAll("[data-auth-mode]")];
const loginForm = element("login-form");
const demoForm = element("demo-form");
const authButtons = document.querySelectorAll("#auth button");
const registerForm = element("register-form");
const transactionFilters = element("transaction-filters");
const budgetFilters = element("budget-filters");
const editor = element("editor");
const confirmation = element("confirmation");
const confirmationForm = element("confirmation-form");
const resourceForms = {
  transaction: element("transaction-editor"),
  category: element("category-editor"),
  budget: element("budget-editor")
};
const resources = {
  transaction: { path: "/api/transactions", newTitle: "newTransaction", editTitle: "editTransaction" },
  category: { path: "/api/categories", newTitle: "newCategory", editTitle: "editCategory" },
  budget: { path: "/api/budgets", newTitle: "newBudget", editTitle: "editBudget" }
};
const state = {
  user: null,
  demoEmail: null,
  view: "overview",
  revision: 0,
  pages: {},
  viewData: new Map(),
  catalog: null,
  editorEntry: null,
  pendingDelete: null
};

function values(form) {
  return Object.fromEntries(new FormData(form));
}

function dateValue(date) {
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return [date.getFullYear(), month, day].join("-");
}

function resetFilters() {
  for (const id of ["report-filters", "category-filters", "budget-filters", "transaction-filters"]) {
    element(id).reset();
  }

  const now = new Date();
  const report = element("report-filters").elements;
  report.from.value = dateValue(new Date(now.getFullYear(), now.getMonth(), 1));
  report.to.value = dateValue(new Date(now.getFullYear(), now.getMonth() + 1, 0));
  budgetFilters.elements.month.value = report.from.value.slice(0, 7);
}

function submit(form, action, errorId) {
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const submitButton = form.querySelector('button[type="submit"]');
    if (submitButton.disabled) return;

    const fields = values(form);
    const isAuthForm = form.closest("#auth") !== null;
    submitButton.disabled = true;
    if (isAuthForm) authButtons.forEach(button => { button.disabled = true; });
    form.setAttribute("aria-busy", "true");
    showMessage(errorId);
    try {
      await action(fields);
    } catch (error) {
      if (!(error instanceof SessionChangedError)) showMessage(errorId, error);
    } finally {
      submitButton.disabled = false;
      if (isAuthForm) authButtons.forEach(button => { button.disabled = false; });
      form.removeAttribute("aria-busy");
    }
  });
}

function selectAuthMode(mode) {
  loginForm.hidden = mode !== "login";
  demoForm.hidden = loginForm.hidden;
  registerForm.hidden = mode !== "register";
  setText(element("auth-form-title"), mode === "login" ? "signInTitle" : "createAccountTitle");
  authModes.forEach(button => { button.closest("[data-auth-switch]").hidden = button.dataset.authMode === mode; });
  showMessage("auth-error");
  showMessage("auth-notice");
}

function setUser(user) {
  state.user = user;
  renderAccountName();
}

function renderAccountName() {
  const name = element("account-name");
  const user = state.user;
  const localDemo = user?.displayName === "Conta de demonstração" && user.email.toLowerCase() === state.demoEmail;
  if (user?.isGuest || localDemo) {
    setText(name, "demoAccount");
  } else {
    delete name.dataset.i18n;
    name.textContent = user?.displayName ?? "";
  }
}

function endSession(message = "") {
  setSession(null);
  setUser(null);
  state.viewData.clear();
  state.catalog = null;
  state.editorEntry = null;
  state.pendingDelete = null;
  state.revision++;
  editor.close();
  confirmation.close();
  for (const id of ["transaction-rows", "category-rows", "budget-rows",
    "transactions-pagination", "categories-pagination", "budgets-pagination"]) {
    element(id).replaceChildren();
  }
  clearSummary();
  fillCategories(transactionFilters.elements.categoryId, [], "allCategories");
  for (const form of Object.values(resourceForms)) form.reset();
  resourceForms.transaction.elements.categoryId.replaceChildren();
  resourceForms.budget.elements.categoryId.replaceChildren();
  confirmationForm.reset();
  element("workspace").hidden = true;
  element("auth").hidden = false;
  element("profile-form").reset();
  element("password-form").reset();
  registerForm.reset();
  loginForm.reset();
  selectAuthMode("login");
  showMessage("auth-notice", message);
  loginForm.elements.email.focus();
}

async function startSession(session) {
  setSession(session.accessToken, () => endSession("sessionExpired"));
  state.catalog = null;
  state.pages = {};
  setUser(session.user);
  element("workspace").querySelector('[data-view="account"]').hidden = session.user.isGuest;
  setText(element("logout"), session.user.isGuest ? "exitDemo" : "signOut");
  resetFilters();
  element("auth").hidden = true;
  element("workspace").hidden = false;
  await selectView("overview");
}

async function selectView(view) {
  state.view = view;
  for (const control of navigation) {
    const matches = control.dataset.view === view;
    element(control.dataset.view + "-view").hidden = !matches;
    if (matches) {
      control.setAttribute("aria-current", "page");
      setText(element("view-title"), control.dataset.i18n);
    } else {
      control.removeAttribute("aria-current");
    }
  }

  showMessage("workspace-notice");
  element("view-title").focus();
  await refresh();
}

async function getCatalog() {
  if (!state.catalog) {
    const loading = fetchCategories();
    state.catalog = loading;
    loading.catch(() => {
      if (state.catalog === loading) state.catalog = null;
    });
  }
  return state.catalog;
}

async function fetchCategories() {
  const categories = [];
  let page = 1;
  let totalPages;
  do {
    const result = await request("/api/categories", { query: { page, pageSize: 100 } });
    categories.push(...result.items);
    totalPages = result.totalPages;
    page++;
  } while (page <= totalPages);
  return categories;
}

function categoriesOfKind(catalog, kind) {
  return kind ? catalog.filter(category => category.kind === kind) : catalog;
}

function pageQuery(filters, view) {
  return { ...filters, page: state.pages[view] ?? 1, pageSize: 10 };
}

const loaders = {
  overview: () => request("/api/reports/summary", { query: values(element("report-filters")) }),
  async transactions() {
    const filters = values(transactionFilters);
    const catalog = await getCatalog();
    const choices = categoriesOfKind(catalog, filters.kind);
    if (!choices.some(choice => choice.id === filters.categoryId)) filters.categoryId = "";
    const result = await request("/api/transactions", { query: pageQuery(filters, "transactions") });
    return { result, catalog };
  },
  categories: () => request("/api/categories", { query: pageQuery(values(element("category-filters")), "categories") }),
  budgets: () => request("/api/budgets", {
    query: pageQuery({ month: budgetFilters.elements.month.value + "-01" }, "budgets")
  }),
  account: () => request("/api/users/me")
};

function editActions(resource) {
  return {
    edit: item => openEditor(resource, item),
    remove: item => openConfirmation(resource, item)
  };
}

const presenters = {
  overview: (result, { preserveState }) => renderSummary(result, preserveState),
  transactions(result, { catalog, preserveState }) {
    if (!preserveState) {
      const { kind, categoryId } = transactionFilters.elements;
      fillCategories(categoryId, categoriesOfKind(catalog, kind.value), "allCategories", categoryId.value);
    }
    renderTransactions(result.items, editActions("transaction"));
  },
  categories: result => renderCategories(result.items, editActions("category")),
  budgets: result => renderBudgets(result.items, editActions("budget")),
  account(user) {
    setUser(user);
    const form = element("profile-form").elements;
    form.displayName.value = user.displayName;
    form.email.value = user.email;
  }
};

function presentView(view, { result, catalog }, preserveState = false) {
  presenters[view](result, { catalog, preserveState });
  if (result.items) {
    renderPagination(view, result, page => {
      state.pages[view] = page;
      refresh();
    });
  }
}

initializeLanguage(() => {
  for (const [view, data] of state.viewData) {
    presentView(view, data, true);
  }
});

async function refresh() {
  if (!state.user) return;
  const revision = ++state.revision;
  const view = state.view;
  element("loading").hidden = false;
  showMessage("workspace-error");
  try {
    const data = await loaders[view]();
    if (revision !== state.revision) return;
    const result = data.result ?? data;
    if (result.totalPages > 0 && result.page > result.totalPages) {
      state.pages[view] = result.totalPages;
      return await refresh();
    }

    if (result.items && !result.totalPages) state.pages[view] = 1;
    const viewData = { result, catalog: data.catalog };
    if (view !== "account") state.viewData.set(view, viewData);
    presentView(view, viewData);
  } catch (error) {
    if (revision === state.revision) showMessage("workspace-error", error);
  } finally {
    if (revision === state.revision) element("loading").hidden = true;
  }
}

async function openEditor(resource, item = null) {
  const revision = state.revision;
  const form = resourceForms[resource];
  const fields = form.elements;
  try {
    const allCategories = resource === "category" ? [] : await getCatalog();
    if (revision !== state.revision || editor.open) return;
    const catalog = resource === "budget" ? categoriesOfKind(allCategories, "Expense") : allCategories;
    if (resource !== "category" && !catalog.length) {
      showMessage("workspace-error", resource === "budget"
        ? "budgetNeedsCategory"
        : "transactionNeedsCategory");
      return;
    }

    state.editorEntry = { resource, item, catalog };
    Object.values(resourceForms).forEach(candidate => { candidate.hidden = candidate !== form; });
    form.reset();
    showMessage("editor-error");
    if (resource === "category") {
      fields.name.value = item?.name ?? "";
      fields.kind.value = item?.kind ?? "Expense";
      fields.kind.disabled = Boolean(item);
    } else if (resource === "transaction") {
      fields.kind.value = item?.kind ?? (catalog.some(category => category.kind === "Expense") ? "Expense" : "Income");
      fields.date.value = item?.date ?? dateValue(new Date());
      fields.amount.value = item?.amount ?? "";
      fields.description.value = item?.description ?? "";
      fillCategories(fields.categoryId, categoriesOfKind(catalog, fields.kind.value), "selectCategory", item?.categoryId);
    } else {
      fields.month.value = item?.month.slice(0, 7) ?? budgetFilters.elements.month.value;
      fields.limit.value = item?.limit ?? "";
      fillCategories(fields.categoryId, catalog, "selectCategory", item?.categoryId);
    }

    const { newTitle, editTitle } = resources[resource];
    setText(element("editor-title"), item ? editTitle : newTitle);
    editor.showModal();
  } catch (error) {
    if (revision === state.revision) showMessage("workspace-error", error);
  }
}

async function saveResource(fields) {
  const { resource, item } = state.editorEntry;
  const { path } = resources[resource];
  if (resource === "transaction") fields.amount = Number(fields.amount);
  if (resource === "budget") {
    fields.limit = Number(fields.limit);
    fields.month += "-01";
  }

  const saved = await request(item ? path + "/" + item.id : path, { method: item ? "PUT" : "POST", body: fields });
  if (resource === "category") state.catalog = null;
  if (resource === "budget") budgetFilters.elements.month.value = saved.month.slice(0, 7);
  state.pages[state.view] = 1;
  editor.close();
  showMessage("workspace-notice", item ? "changesSaved" : "recordCreated");
  await refresh();
}

function openConfirmation(resource, item) {
  const isAccount = resource === "account";
  state.pendingDelete = { resource, item };
  confirmationForm.reset();
  const password = confirmationForm.elements.currentPassword;
  password.required = isAccount;
  password.disabled = !isAccount;
  element("confirm-password").hidden = !isAccount;
  setText(element("confirmation-text"), isAccount ? "confirmAccount" : "confirmRecord");
  showMessage("confirmation-error");
  confirmation.showModal();
  if (!isAccount) confirmation.querySelector('[data-close="confirmation"]:not([aria-label])').focus();
}

async function deleteResource(fields) {
  const { resource, item } = state.pendingDelete;
  if (resource === "account") {
    await request("/api/users/me", { method: "DELETE", body: fields });
    endSession("accountDeleted");
    return;
  }

  await request(resources[resource].path + "/" + item.id, { method: "DELETE" });
  if (resource === "category") state.catalog = null;
  confirmation.close();
  showMessage("workspace-notice", "recordDeleted");
  await refresh();
}

authModes.forEach(button => button.addEventListener("click", () => selectAuthMode(button.dataset.authMode)));
navigation.forEach(button => button.addEventListener("click", () => selectView(button.dataset.view)));
document.querySelectorAll("[data-create]").forEach(button =>
  button.addEventListener("click", () => openEditor(button.dataset.create)));
document.querySelectorAll("[data-close]").forEach(button => {
  button.addEventListener("click", () => {
    const dialog = element(button.dataset.close);
    if (!dialog.querySelector('[aria-busy="true"]')) dialog.close();
  });
});
for (const dialog of [editor, confirmation]) {
  dialog.addEventListener("cancel", event => {
    if (dialog.querySelector('[aria-busy="true"]')) event.preventDefault();
  });
}
element("logout").addEventListener("click", async () => {
  if (!state.user?.isGuest) return endSession();
  const logout = element("logout");
  logout.disabled = true;
  try {
    await request("/api/demo", { method: "DELETE" });
  } catch (error) {
    // An expired or unreachable session is reclaimed when another demo starts.
    if (error instanceof SessionChangedError) return;
  } finally {
    logout.disabled = false;
  }
  endSession();
});
element("delete-account").addEventListener("click", () => openConfirmation("account"));

submit(loginForm, async body => {
  const session = await request("/api/auth/login", { method: "POST", body, anonymous: true });
  loginForm.reset();
  await startSession(session);
}, "auth-error");

submit(demoForm, async () => {
  const button = element("use-demo");
  setText(button, "preparingDemo");
  showMessage("auth-notice");
  try {
    const session = await request("/api/demo", { method: "POST", anonymous: true });
    loginForm.reset();
    await startSession(session);
  } finally {
    setText(button, "tryDemo");
  }
}, "auth-error");

submit(registerForm, async body => {
  await request("/api/auth/register", { method: "POST", body, anonymous: true });
  registerForm.reset();
  selectAuthMode("login");
  loginForm.elements.email.value = body.email;
  showMessage("auth-notice", "accountCreated");
  loginForm.elements.password.focus();
}, "auth-error");

for (const [id, view] of Object.entries({
  "report-filters": "overview", "category-filters": "categories",
  "budget-filters": "budgets", "transaction-filters": "transactions"
})) {
  submit(element(id), () => {
    state.pages[view] = 1;
    return refresh();
  }, "workspace-error");
}

transactionFilters.elements.kind.addEventListener("change", async () => {
  const revision = state.revision;
  try {
    const catalog = await getCatalog();
    if (revision !== state.revision) return;
    const { kind, categoryId } = transactionFilters.elements;
    fillCategories(categoryId, categoriesOfKind(catalog, kind.value), "allCategories", categoryId.value);
  } catch (error) {
    if (revision === state.revision) showMessage("workspace-error", error);
  }
});

resourceForms.transaction.elements.kind.addEventListener("change", () => {
  const { kind, categoryId } = resourceForms.transaction.elements;
  fillCategories(categoryId, categoriesOfKind(state.editorEntry.catalog, kind.value), "selectCategory");
});

Object.values(resourceForms).forEach(form => submit(form, saveResource, "editor-error"));
submit(confirmationForm, deleteResource, "confirmation-error");
submit(element("profile-form"), async body => {
  setUser(await request("/api/users/me", { method: "PUT", body }));
  element("profile-form").elements.currentPassword.value = "";
  showMessage("workspace-notice", "profileSaved");
}, "workspace-error");
submit(element("password-form"), async body => {
  await request("/api/users/me/password", { method: "PUT", body });
  endSession("passwordChanged");
}, "workspace-error");

request("/api/demo", { anonymous: true }).then(demo => {
  if (!demo?.enabled || !demo.email) return;
  state.demoEmail = demo.email.toLowerCase();
  renderAccountName();
}).catch(() => {});
