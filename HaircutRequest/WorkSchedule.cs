public class WorkSchedule
{
    public TimeOnly Open {get; set;} = new TimeOnly();
    public TimeOnly Close {get; set;} = new TimeOnly();
    public TimeSpan Step {get; set;} = TimeSpan.FromMinutes(30);
}