using FinanceTracker.Api.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Features.Categories;

[ApiController]
[Authorize]
[Route("api/categories")]
[ProducesResponseType<ValidationProblemDetails>(400)]
[ProducesResponseType<ProblemDetails>(401)]
[ProducesResponseType<ProblemDetails>(404)]
[ProducesResponseType<ProblemDetails>(409)]
public sealed class CategoriesController(CategoryService categories) : AuthenticatedController
{
    [HttpGet]
    public async Task<ActionResult<PageResult<CategoryResponse>>> List(
        [FromQuery] CategoryQuery query, CancellationToken cancellationToken) =>
        await categories.ListAsync(UserId, query, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        await categories.GetAsync(UserId, id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<CategoryResponse>(201)]
    public async Task<ActionResult<CategoryResponse>> Create(
        CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await categories.CreateAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = category.Id }, category);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> Update(
        Guid id, RenameCategoryRequest request, CancellationToken cancellationToken) =>
        await categories.RenameAsync(UserId, id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await categories.DeleteAsync(UserId, id, cancellationToken);
        return NoContent();
    }
}
