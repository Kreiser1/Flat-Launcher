namespace WebAPI.Controllers
{
	using Core;

	using Microsoft.AspNetCore.Authorization;
	using Microsoft.AspNetCore.Mvc;

	using Schema;

	[ApiController]
	[Route("api/categories")]
	public sealed class CategoriesController : ControllerBase
	{
		[HttpGet]
		[AllowAnonymous]
		public async Task<ActionResult<IEnumerable<CategoryResponseDto>>> Get([FromQuery] string? name = null) =>
			Ok((await Category.LoadAsync(name))
				.Select(category => new CategoryResponseDto(category.CategoryId, category.Name)));

		[HttpPost]
		[Authorize(Roles = Core.Roles.Moderator + "," + Core.Roles.Administrator)]
		public async Task<ActionResult<CategoryResponseDto>> Create([FromBody] CreateCategoryRequestDto dto)
		{
			if (string.IsNullOrWhiteSpace(dto.Name))
				return BadRequest("Не все поля заполнены.");

			Category? category = await Category.CreateAsync(dto.Name);

			return category is null
				? BadRequest("Не удалось создать категорию.")
				: CreatedAtAction(nameof(Get), new { categoryId = category.CategoryId },
					new CategoryResponseDto(category.CategoryId, category.Name));
		}

		[HttpPut("{categoryId:guid}")]
		[Authorize(Roles = Core.Roles.Moderator + "," + Core.Roles.Administrator)]
		public async Task<ActionResult<CategoryResponseDto>> Update(Guid categoryId, [FromBody] EditCategoryRequestDto dto)
		{
			if (string.IsNullOrWhiteSpace(dto.Name))
				return BadRequest("Не все поля заполнены");

			Category? category = await Category.EditAsync(categoryId, dto.Name);

			return category is null
				? NotFound("Такой категории не существует.")
				: Ok(new CategoryResponseDto(category.CategoryId, category.Name));
		}

		[HttpDelete("{categoryId:guid}")]
		[Authorize(Roles = Core.Roles.Administrator)]
		public async Task<IActionResult> Delete(Guid categoryId) =>
			await Category.DeleteAsync(categoryId) ? NoContent() : NotFound();
	}
}