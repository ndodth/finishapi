namespace PCF.API.Modules.DeliveryRound.Dtos;

public class DeliveryRoundDto
{
    public string? Id { get; set; }

    public DateTime RoundDate { get; set; }

    public int RoundNo { get; set; } = 1;

    public DateTime StartTime { get; set; }

    public string Status { get; set; } = "OPEN";
}
