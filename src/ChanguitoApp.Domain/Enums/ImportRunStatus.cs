namespace ChanguitoApp.Domain.Enums
{
    public enum ImportRunStatus
    {
        Running = 0,
        Succeeded = 1,
        Failed = 2,
        PartiallySucceeded = 3,
        Skipped = 4 // La fuente no cambió desde la última corrida exitosa
    }
}
