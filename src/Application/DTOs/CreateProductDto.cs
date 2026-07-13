using System.Collections.Generic;

namespace Application.DTOs;

public class CreateProductDto
{
    public string ProductName { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public List<CreateItemDto> Items { get; set; } = new();
}

