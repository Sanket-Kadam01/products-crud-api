namespace Application.DTOs;

public class ItemDto : CreateItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
}

