const messages = {
  language: ["Idioma","Language"],
  metaDescription: ["Acompanhe receitas, despesas e orçamentos com o Finance Tracker.","Track income, expenses, and budgets with Finance Tracker."],
  signInTitle: ["Entre na sua conta","Sign in to your account"],
  createAccountTitle: ["Crie sua conta","Create your account"],
  email: ["E-mail","Email"],
  password: ["Senha","Password"],
  signIn: ["Entrar","Sign in"],
  tryDemo: ["Experimentar demonstração","Try the demo"],
  demoInfo: ["Sem cadastro. Use dados fictícios nesta sessão temporária.","No signup needed. Use sample data in this temporary session."],
  preparingDemo: ["Preparando demonstração…","Preparing demo…"],
  exitDemo: ["Sair da demonstração","Exit demo"],
  demoAccount: ["Conta de demonstração","Demo account"],
  noAccount: ["Ainda não tem conta?","Need an account?"],
  hasAccount: ["Já tem conta?","Already have an account?"],
  createAccount: ["Criar conta","Create account"],
  name: ["Nome","Name"],
  minimumPassword: ["Mínimo de 12 caracteres.","At least 12 characters."],
  navigation: ["Seções da aplicação","App sections"],
  overview: ["Visão geral","Overview"],
  transactions: ["Lançamentos","Transactions"],
  categories: ["Categorias","Categories"],
  budgets: ["Orçamentos","Budgets"],
  account: ["Minha conta","My account"],
  signOut: ["Sair","Sign out"],
  loading: ["Carregando dados.","Loading data."],
  startDate: ["Data inicial","Start date"],
  endDate: ["Data final","End date"],
  applyPeriod: ["Aplicar período","Apply date range"],
  periodBalance: ["Saldo do período","Period balance"],
  totalIncome: ["Receitas","Income"],
  totalExpenses: ["Despesas","Expenses"],
  cashFlow: ["Receitas e despesas","Income and expenses"],
  legend: ["Legenda","Legend"],
  emptyChart: ["Sem lançamentos no período.","No transactions in this period."],
  chartRegion: ["Gráfico de receitas e despesas ao longo do período","Income and expenses over time"],
  chartIntervals: ["Intervalos do período","Date intervals"],
  categoryTotals: ["Totais por categoria","Totals by category"],
  from: ["De","From"],
  to: ["Até","To"],
  type: ["Tipo","Type"],
  allTypes: ["Todos","All types"],
  income: ["Receita","Income"],
  expense: ["Despesa","Expense"],
  category: ["Categoria","Category"],
  allCategories: ["Todas","All categories"],
  filter: ["Filtrar","Filter"],
  newTransaction: ["Novo lançamento","New transaction"],
  transactionTable: ["Tabela de lançamentos","Transactions table"],
  date: ["Data","Date"],
  descriptionAndCategory: ["Descrição e categoria","Description and category"],
  amount: ["Valor","Amount"],
  actions: ["Ações","Actions"],
  transactionPages: ["Paginação de lançamentos","Transactions pagination"],
  newCategory: ["Nova categoria","New category"],
  categoryTable: ["Tabela de categorias","Categories table"],
  categoryPages: ["Paginação de categorias","Categories pagination"],
  month: ["Mês","Month"],
  showMonth: ["Ver mês","Show month"],
  monthlyBudgets: ["Orçamentos mensais","Monthly budgets"],
  newBudget: ["Novo orçamento","New budget"],
  budgetPages: ["Paginação de orçamentos","Budgets pagination"],
  profile: ["Perfil","Profile"],
  currentPassword: ["Senha atual","Current password"],
  saveProfile: ["Salvar perfil","Save profile"],
  changePassword: ["Alterar senha","Change password"],
  newPassword: ["Nova senha","New password"],
  deleteAccount: ["Excluir conta","Delete account"],
  deleteAccountWarning: ["Esta ação apaga seu perfil, lançamentos, categorias e orçamentos.","This deletes your profile, transactions, categories, and budgets."],
  deleteMyAccount: ["Excluir minha conta","Delete my account"],
  close: ["Fechar","Close"],
  saveCategory: ["Salvar categoria","Save category"],
  amountInReais: ["Valor (R$)","Amount (R$)"],
  description: ["Descrição","Description"],
  saveTransaction: ["Salvar lançamento","Save transaction"],
  expenseCategory: ["Categoria de despesa","Expense category"],
  limitInReais: ["Limite (R$)","Limit (R$)"],
  saveBudget: ["Salvar orçamento","Save budget"],
  confirmDeletion: ["Confirmar exclusão","Confirm deletion"],
  cancel: ["Cancelar","Cancel"],
  delete: ["Excluir","Delete"],
  sessionExpired: ["Sua sessão expirou. Entre novamente.","Your session has expired. Sign in again."],
  budgetNeedsCategory: ["Crie uma categoria de despesa antes de definir um orçamento.","Create an expense category before setting a budget."],
  transactionNeedsCategory: ["Crie uma categoria antes de registrar um lançamento.","Create a category before adding a transaction."],
  selectCategory: ["Selecione","Select a category"],
  editTransaction: ["Editar lançamento","Edit transaction"],
  editCategory: ["Editar categoria","Edit category"],
  editBudget: ["Editar orçamento","Edit budget"],
  changesSaved: ["Alterações salvas.","Changes saved."],
  recordCreated: ["Registro criado.","Record added."],
  confirmAccount: ["Confirme sua senha para excluir a conta e todos os dados associados.","Confirm your password to delete your account and all its data."],
  confirmRecord: ["Excluir este registro? A exclusão é permanente.","Delete this record? This action is permanent."],
  accountDeleted: ["Sua conta foi excluída.","Your account was deleted."],
  recordDeleted: ["Registro excluído.","Record deleted."],
  accountCreated: ["Conta criada. Entre com seu e-mail e senha.","Account created. Sign in with your email and password."],
  profileSaved: ["Perfil atualizado.","Profile updated."],
  passwordChanged: ["Senha alterada. Entre novamente com a nova senha.","Password changed. Sign in again with your new password."],
  emptyCategoryTotals: ["Nenhum lançamento neste período.","No transactions in this period."],
  edit: ["Editar","Edit"],
  editItem: ["Editar {name}","Edit {name}"],
  deleteItem: ["Excluir {name}","Delete {name}"],
  noDescription: ["Sem descrição","No description"],
  noTransactions: ["Nenhum lançamento para os filtros selecionados.","No transactions match these filters."],
  noCategories: ["Nenhuma categoria encontrada.","No categories found."],
  budgetUsage: ["{percent}% utilizado","{percent}% used"],
  overBudget: ["{amount} acima do limite","{amount} over budget"],
  remainingBudget: ["{amount} restantes","{amount} remaining"],
  budgetSpending: ["{spent} de {limit}","{spent} of {limit}"],
  noBudgets: ["Nenhum orçamento neste mês.","No budgets for this month."],
  previous: ["Anterior","Previous"],
  next: ["Próxima","Next"],
  pageCount: ["Página {page} de {totalPages}","Page {page} of {totalPages}"],
  oneRecord: ["1 registro","1 record"],
  recordCount: ["{count} registros","{count} records"],
  chartAmounts: ["Receitas {income} · Despesas {expense}","Income {income} · Expenses {expense}"],
  connectionError: ["Não foi possível conectar à API. Tente novamente.","Could not connect to the API. Try again."],
  invalidResponse: ["A API retornou uma resposta inválida. Tente novamente.","The API returned an invalid response. Try again."],
  missingResponse: ["A API não retornou os dados esperados.","The API did not return the expected data."],
  invalidCredentials: ["E-mail ou senha incorretos.","Incorrect email or password."],
  notFound: ["O registro não foi encontrado. Atualize os dados e tente novamente.","The record was not found. Refresh the data and try again."],
  tooManyRequests: ["Muitas tentativas. Aguarde um momento e tente novamente.","Too many attempts. Wait a moment and try again."],
  serverError: ["O servidor encontrou um erro. Tente novamente em instantes.","The server encountered an error. Try again in a moment."],
  invalidFields: ["Confira os campos e tente novamente.","Check the fields and try again."],
  forbidden: ["Você não tem permissão para realizar esta ação.","You do not have permission to perform this action."],
  conflict: ["Os dados foram alterados ou já estão em uso. Atualize a página e tente novamente.","The data changed or is already in use. Refresh and try again."],
  requestFailed: ["O pedido não pôde ser concluído.","The request could not be completed."],
  resourceChanged: ["O registro mudou. Atualize os dados e tente novamente.","The resource changed. Reload it and try again."],
  emailInUse: ["Já existe uma conta com este e-mail.","An account already uses this email."],
  duplicateCategory: ["Já existe uma categoria com este nome e tipo.","A category with this name and type already exists."],
  duplicateBudget: ["Já existe um orçamento para esta categoria e mês.","A budget already exists for this category and month."],
  categoryInUse: ["A categoria está em uso ou foi alterada. Atualize os dados e tente novamente.","The category is in use or was changed. Reload the data and try again."],
  accountChanged: ["A conta mudou. Entre novamente e repita a solicitação.","The account changed. Sign in again and retry the request."],
  invalidAmount: ["Informe um valor positivo de até 999.999.999,99, com no máximo duas casas decimais.","Enter a positive amount up to 999999999.99 with at most two decimal places."],
  invalidDate: ["Informe uma data entre 01/01/1900 e 31/12/2100.","Enter a date between 1900-01-01 and 2100-12-31."],
  invalidMonth: ["Informe o primeiro dia de um mês entre 1900 e 2100.","Enter the first day of a month between 1900 and 2100."],
  reversedDates: ["A data final deve ser igual ou posterior à data inicial.","The end date must be on or after the start date."],
  wrongPassword: ["A senha atual está incorreta.","The current password is incorrect."],
  chooseIncomeCategory: ["Selecione uma categoria de receita.","Choose a category of type Income."],
  chooseExpenseCategory: ["Selecione uma categoria de despesa.","Choose a category of type Expense."],
};

const defaultLocale = "pt-BR";
const englishLocale = "en-US";
const storageKey = "finance-tracker-language";

let locale = defaultLocale;

export function translate(key, values = {}) {
  const message = Object.hasOwn(messages, key) ? messages[key][locale === englishLocale ? 1 : 0] : key;
  return message.replace(/\{(\w+)\}/g, (token, name) => Object.hasOwn(values, name) ? values[name] : token);
}

export function setText(node, key) {
  node.dataset.i18n = key;
  node.textContent = translate(key);
}

const languageControls = () => document.querySelectorAll("[data-language]");

function applyLanguage(value) {
  locale = value === englishLocale ? englishLocale : defaultLocale;
  try {
    localStorage.setItem(storageKey, locale);
  } catch {
    // The current page still works when storage is unavailable.
  }

  document.documentElement.lang = locale;
  for (const control of languageControls()) control.value = locale;
  for (const node of document.querySelectorAll("[data-i18n]")) {
    node.textContent = translate(node.dataset.i18n);
  }
  for (const node of document.querySelectorAll("[data-i18n-aria]")) {
    node.setAttribute("aria-label", translate(node.dataset.i18nAria));
  }
  const description = document.querySelector('meta[name="description"]');
  description.content = translate("metaDescription");
}

export function initializeLanguage(onChange) {
  let preference;
  try {
    preference = localStorage.getItem(storageKey);
  } catch {
    // Fall back to Portuguese when storage is unavailable.
  }
  applyLanguage(preference);
  for (const control of languageControls()) {
    control.addEventListener("change", () => {
      applyLanguage(control.value);
      onChange();
    });
  }
}

const currencyOptions = { style: "currency", currency: "BRL", currencyDisplay: "narrowSymbol" };

function createFormatters(language) {
  const date = options => new Intl.DateTimeFormat(language, { ...options, timeZone: "UTC" });
  return {
    currency: new Intl.NumberFormat(language, currencyOptions),
    compact: new Intl.NumberFormat(language, { ...currencyOptions, notation: "compact", maximumFractionDigits: 1 }),
    number: new Intl.NumberFormat(language, { maximumFractionDigits: 2 }),
    date: date({ day: "2-digit", month: "2-digit", year: "numeric" }),
    day: date({ day: "2-digit", month: "2-digit" }),
    month: date({ month: "short", year: "numeric" }),
    monthName: date({ month: "short" }),
    range: date({ dateStyle: "long" })
  };
}

const formatters = {
  [defaultLocale]: createFormatters(defaultLocale),
  [englishLocale]: createFormatters(englishLocale)
};

function utcDate(value) {
  return new Date(value + "T00:00:00Z");
}

export function formatCurrency(value, compact = false) {
  return formatters[locale][compact ? "compact" : "currency"].format(value);
}

export function formatNumber(value) {
  return formatters[locale].number.format(value);
}

export function formatDate(value, style) {
  return formatters[locale][style].format(utcDate(value));
}

export function formatChartInterval(from, to, { language = locale, compact = false } = {}) {
  const dates = formatters[language];
  const start = utcDate(from);
  const end = utcDate(to);
  if (from === to) return dates.day.format(start);

  const sameMonth = from.slice(0, 7) === to.slice(0, 7);
  const lastDay = new Date(Date.UTC(end.getUTCFullYear(), end.getUTCMonth() + 1, 0));
  if (start.getUTCDate() === 1 && end.getUTCDate() === lastDay.getUTCDate()) {
    const first = dates.month.format(start);
    return sameMonth ? first : first + "–" + dates.month.format(end);
  }

  if (!sameMonth) {
    const label = start.getUTCFullYear() === end.getUTCFullYear() ? dates.day : dates.date;
    return label.format(start) + "–" + label.format(end);
  }

  if (language === englishLocale) {
    const days = start.getUTCDate() + "–" + end.getUTCDate();
    return dates.monthName.format(start) + (compact ? "\n" : " ") + days;
  }
  if (compact) return from.slice(-2) + "–" + to.slice(-2) + "\n" + dates.monthName.format(start);
  return from.slice(-2) + "–" + dates.day.format(end);
}

export function formatDateRange(from, to) {
  return formatters[locale].range.formatRange(utcDate(from), utcDate(to));
}
