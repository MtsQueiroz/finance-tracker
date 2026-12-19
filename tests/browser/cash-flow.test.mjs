import assert from "node:assert/strict";
import test from "node:test";
import { formatChartInterval } from "../../src/FinanceTracker.Api/wwwroot/i18n.js";

test("weekly labels include the last day, even for a partial week", () => {
  assert.equal(formatChartInterval("2026-12-15", "2026-12-21"), "15–21/12");
  assert.equal(formatChartInterval("2026-12-29", "2026-12-31"), "29–31/12");
  assert.equal(formatChartInterval("2026-12-01", "2026-12-07", { language: "en-US" }), "Dec 1–7");
});

test("a single day is shown once in the selected locale", () => {
  assert.equal(formatChartInterval("2026-12-15", "2026-12-15"), "15/12");
  assert.equal(formatChartInterval("2026-12-15", "2026-12-15", { language: "en-US" }), "12/15");
});

test("a range crossing a month or year identifies both endpoints", () => {
  assert.equal(formatChartInterval("2026-11-28", "2026-12-04"), "28/11–04/12");
  assert.equal(formatChartInterval("2026-12-28", "2027-01-03"), "28/12/2026–03/01/2027");
});

test("only complete months use month labels, including leap February", () => {
  assert.equal(formatChartInterval("2028-02-01", "2028-02-29", { language: "en-US" }), "Feb 2028");
  assert.equal(formatChartInterval("2028-02-01", "2028-02-28"), "01–28/02");
  assert.equal(formatChartInterval("2026-12-01", "2027-01-31", { language: "en-US" }), "Dec 2026–Jan 2027");
});

test("narrow screens can stack the month and day range", () => {
  const from = "2026-12-15";
  const to = "2026-12-21";
  assert.match(formatChartInterval(from, to, { compact: true }), /^15–21\ndez\.?$/);
  assert.equal(formatChartInterval(from, to, { compact: true, language: "en-US" }), "Dec\n15–21");
});
