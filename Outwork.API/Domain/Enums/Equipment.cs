namespace Outwork.API.Domain.Enums;

[Flags]
public enum Equipment
{
    None = 0,
    Dumbbells = 1,
    Barbell = 2,
    PullUpBar = 4,
    Bench = 8,
    Machines = 16,
    ResistanceBands = 32,
    FullGym = Dumbbells | Barbell | PullUpBar | Bench | Machines
}
