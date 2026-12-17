using FinanceTracker.Api.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Features.Transactions;

[ApiController]
[Authorize]
[Route("api/transactions")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(404)]
[ProducesResponseType<ProblemDetails>(409)]
public sealed class TransactionsController(TransactionService transactions) : AuthenticatedController
{
    [HttpGet]
    public async Task<ActionResult<PageResult<TransactionResponse>>> List(
        [FromQuery] TransactionQuery query, CancellationToken cancellationToken) =>
        await transactions.ListAsync(UserId, query, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        await transactions.GetAsync(UserId, id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<TransactionResponse>(201)]
    public async Task<ActionResult<TransactionResponse>> Create(
        SaveTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await transactions.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = transaction.Id }, transaction);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransactionResponse>> Update(
        Guid id, SaveTransactionRequest request, CancellationToken cancellationToken) =>
        await transactions.UpdateAsync(UserId, id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await transactions.DeleteAsync(UserId, id, cancellationToken);
        return NoContent();
    }
}
