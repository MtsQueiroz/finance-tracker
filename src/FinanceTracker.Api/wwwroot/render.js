import { renderCashFlow } from "./cash-flow.js";
import { formatCurrency, formatDate, formatDateRange, formatNumber, setText, translate } from "./i18n.js";

export const element = id => document.getElementById(id);

export function showMessage(id, message = "") {
  const target = element(id);
  setText(target, message?.messageKey ?? message?.message ?? message);
  target.hidden = !message;
}

export function kindLabel(kind) {
  return translate(kind === "Income" ? "income" : "expense");
}

function create(tag, text, className) {
  const node = document.createElement(tag);
  if (text !== undefined) node.textContent = text;
  if (className) node.className = className;
  return node;
}

function button(label, action, className) {
  const control = create("button", label, className);
  control.type = "button";
  control.addEventListener("click", action);
  return control;
}

function progress(value, label) {
  const bar = create("progress");
  bar.max = 100;
  bar.value = Math.max(0, Math.min(100, value));
  bar.classList.toggle("over", value > 100);
  bar.setAttribute("aria-label", label);
  return bar;
}

export function renderSummary(summary, preserveSelection) {
  element("summary-income").textContent = formatCurrency(summary.income);
  element("summary-expense").textContent = formatCurrency(summary.expense);
  element("summary-period").textContent = formatDateRange(summary.from, summary.to);
  renderCashFlow(summary.cashFlow, true, preserveSelection);
  const balance = element("summary-balance");
  balance.textContent = formatCurrency(summary.balance);
  balance.classList.toggle("negative", summary.balance < 0);
  balance.classList.toggle("positive", summary.balance >= 0);

  const categories = element("report-categories");
  categories.replaceChildren();
  for (const row of summary.categories) {
    const item = create("li");
    const label = create("div", undefined, "bar-label");
    const name = create("span", row.categoryName + " · " + kindLabel(row.kind));
    const total = row.kind === "Income" ? summary.income : summary.expense;
    const share = total ? row.total / total * 100 : 0;
    label.append(name, create("strong", formatCurrency(row.total)));
    const bar = progress(share, name.textContent + " · " + formatNumber(share) + "%");
    bar.classList.toggle("expense-progress", row.kind === "Expense");
    item.append(label, bar);
    categories.append(item);
  }

  if (!summary.categories.length) {
    categories.append(create("li", translate("emptyCategoryTotals"), "empty"));
  }
}

export function clearSummary() {
  for (const id of ["summary-income", "summary-expense", "summary-balance"]) {
    element(id).textContent = "–";
  }
  element("summary-balance").classList.remove("positive", "negative");
  element("summary-period").textContent = "";
  element("report-categories").replaceChildren();
  renderCashFlow([], false);
}

function rowActions(edit, remove, label) {
  const actions = create("div", undefined, "row-actions");
  const editButton = button(translate("edit"), edit);
  const deleteButton = button(translate("delete"), remove, "subtle");
  editButton.setAttribute("aria-label", translate("editItem", { name: label }));
  deleteButton.setAttribute("aria-label", translate("deleteItem", { name: label }));
  actions.append(editButton, deleteButton);
  return actions;
}

function emptyTable(body, columns, text) {
  const row = create("tr");
  const cell = create("td", text, "empty");
  cell.colSpan = columns;
  row.append(cell);
  body.append(row);
}

export function renderTransactions(items, actions) {
  const body = element("transaction-rows");
  body.replaceChildren();
  for (const item of items) {
    const row = create("tr");
    const description = create("td", item.description ?? translate("noDescription"));
    const actionCell = create("td");
    description.append(create("small", item.categoryName));
    actionCell.append(rowActions(() => actions.edit(item), () => actions.remove(item),
      item.description ?? item.categoryName));
    const sign = item.kind === "Income" ? "+" : "−";
    const amountClass = item.kind === "Income" ? "number positive" : "number";
    row.append(create("td", formatDate(item.date, "date")), description,
      create("td", kindLabel(item.kind)), create("td", sign + formatCurrency(item.amount), amountClass), actionCell);
    body.append(row);
  }

  if (!items.length) emptyTable(body, 5, translate("noTransactions"));
}

export function renderCategories(items, actions) {
  const body = element("category-rows");
  body.replaceChildren();
  for (const item of items) {
    const row = create("tr");
    const actionCell = create("td");
    actionCell.append(rowActions(() => actions.edit(item), () => actions.remove(item), item.name));
    row.append(create("td", item.name), create("td", kindLabel(item.kind)), actionCell);
    body.append(row);
  }

  if (!items.length) emptyTable(body, 3, translate("noCategories"));
}

export function renderBudgets(items, actions) {
  const list = element("budget-rows");
  list.replaceChildren();
  for (const item of items) {
    const row = create("li");
    const header = create("div", undefined, "budget-header");
    const values = create("div", undefined, "budget-values");
    const usage = translate("budgetUsage", { percent: formatNumber(item.usedPercentage) });
    const remaining = translate(item.remaining < 0 ? "overBudget" : "remainingBudget", {
      amount: formatCurrency(Math.abs(item.remaining))
    });
    header.append(create("strong", item.categoryName),
      rowActions(() => actions.edit(item), () => actions.remove(item), item.categoryName));
    values.append(create("span", translate("budgetSpending", {
      spent: formatCurrency(item.spent), limit: formatCurrency(item.limit)
    })),
      create("span", remaining, item.remaining < 0 ? "negative" : "muted"));
    row.append(header, values, progress(item.usedPercentage, item.categoryName + " · " + usage),
      create("small", usage));
    list.append(row);
  }

  if (!items.length) list.append(create("li", translate("noBudgets"), "empty"));
}

export function renderPagination(view, result, onPage) {
  const controls = element(view + "-pagination");
  if (!result.totalCount) {
    controls.replaceChildren();
    return;
  }

  const previous = button(translate("previous"), () => onPage(result.page - 1));
  const next = button(translate("next"), () => onPage(result.page + 1));
  previous.disabled = result.page <= 1;
  next.disabled = result.page >= result.totalPages;
  const pageLabel = translate("pageCount", { page: formatNumber(result.page), totalPages: formatNumber(result.totalPages) });
  const countLabel = translate(result.totalCount === 1 ? "oneRecord" : "recordCount", {
    count: formatNumber(result.totalCount)
  });
  controls.replaceChildren(previous, create("span", pageLabel + " · " + countLabel), next);
}

export function fillCategories(select, categories, placeholder, selected = "") {
  const prompt = new Option(translate(placeholder), "");
  prompt.dataset.i18n = placeholder;
  select.replaceChildren(prompt);
  for (const category of categories) select.add(new Option(category.name, category.id));
  select.value = categories.some(category => category.id === selected) ? selected : "";
}
