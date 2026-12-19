import { formatChartInterval, formatCurrency, formatDateRange, translate } from "./i18n.js";

function scaleTop(peak) {
  const magnitude = 10 ** Math.floor(Math.log10(peak));
  return magnitude * [1, 2, 2.5, 5, 10].find(step => step * magnitude >= peak);
}

function chartBar(value, max, kind) {
  const bar = document.createElement("span");
  bar.className = "cash-flow-bar " + kind;
  bar.style.height = (value / max * 100) + "%";
  return bar;
}

export function renderCashFlow(points = [], showEmpty = true, preserveSelection = false) {
  const plot = document.getElementById("cash-flow-plot");
  const axis = document.getElementById("cash-flow-axis");
  const detail = document.getElementById("cash-flow-detail");
  const hasValues = points.some(point => point.income > 0 || point.expense > 0);
  document.getElementById("cash-flow-content").hidden = !hasValues;
  document.getElementById("cash-flow-legend").hidden = !hasValues;
  document.getElementById("cash-flow-empty").hidden = hasValues || !showEmpty;
  const previousSelection = preserveSelection ? plot.querySelector('[aria-pressed="true"]')?.dataset.from : null;
  plot.replaceChildren();
  axis.replaceChildren();
  detail.textContent = "";
  if (!hasValues) return;

  const max = scaleTop(Math.max(...points.flatMap(point => [point.income, point.expense])));
  for (const value of [max, max * 0.75, max / 2, max / 4, 0]) {
    const tick = document.createElement("span");
    tick.textContent = formatCurrency(value, true);
    axis.append(tick);
  }

  let selected = null;
  const controls = points.map(point => {
    const label = formatDateRange(point.from, point.to);
    const figures = translate("chartAmounts", {
      income: formatCurrency(point.income), expense: formatCurrency(point.expense)
    });
    const control = document.createElement("button");
    const bars = document.createElement("span");
    const date = document.createElement("span");
    control.type = "button";
    control.dataset.from = point.from;
    control.className = "cash-flow-bucket";
    control.setAttribute("aria-label", label + ". " + figures);
    control.setAttribute("aria-pressed", "false");
    bars.className = "cash-flow-bars";
    bars.setAttribute("aria-hidden", "true");
    bars.append(chartBar(point.income, max, "income"), chartBar(point.expense, max, "expense"));
    date.className = "cash-flow-date";
    const labelText = formatChartInterval(point.from, point.to);
    const compactText = formatChartInterval(point.from, point.to, { compact: true });
    if (labelText === compactText) {
      date.textContent = labelText;
    } else {
      const full = document.createElement("span");
      const compact = document.createElement("span");
      full.textContent = labelText;
      compact.textContent = compactText;
      compact.className = "compact-date";
      date.append(full, compact);
    }
    date.setAttribute("aria-hidden", "true");
    control.append(bars, date);

    function select() {
      selected?.setAttribute("aria-pressed", "false");
      control.setAttribute("aria-pressed", "true");
      selected = control;
      detail.textContent = label + " · " + figures;
    }

    control.addEventListener("click", select);
    return { control, select };
  });
  plot.replaceChildren(...controls.map(entry => entry.control));
  const selectedIndex = points.findIndex(point => point.from === previousSelection);
  const latestActiveIndex = points.findLastIndex(point => point.income > 0 || point.expense > 0);
  controls[selectedIndex >= 0 ? selectedIndex : latestActiveIndex].select();
}
