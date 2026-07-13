using System.Collections.Generic;

namespace Application.DTOs;

public class UpdateProductDto
{
    public string ProductName { get; set; } = string.Empty;
    public List<CreateItemDto> Items { get; set; } = new();
}

