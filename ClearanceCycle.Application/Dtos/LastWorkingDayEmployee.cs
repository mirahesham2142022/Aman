namespace ClearanceCycle.Application.Dtos;

public record LastWorkingDayEmployee
{
    public string? HrId { get; set; }
    public string? Name { get; set; }
    public string? NationalId { get; set; }
    public string? Email { get; set; }
    public string? Username { get; set; }
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public string? Department { get; set; }
    public string? SubDepartment { get; set; }
    public string? LastWorkingDay { get; set; }
}