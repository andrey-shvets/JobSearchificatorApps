namespace ServicesTestFramework.ExampleApi.Repositories.Entities;

public class TestDatabaseEntity(Guid id, string name, int intData)
{
    public Guid Id { get; private set; } = id;
    public string Name { get; private set; } = name;
    public int IntData { get; private set; } = intData;
}
